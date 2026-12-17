# CallbackRegistry

Handing a C# lambda to SDL is two lifetime problems at once:

```csharp
SDL_HintCallbackNative native = HintCallbackWrapper.Create(callback);
SDL.AddHintCallback(name, native, userdataPtr);
// `native` goes out of scope here.
// The GC collects it. SDL still holds the function pointer. Next hint change → access violation.
```

`Marshal.GetFunctionPointerForDelegate` does **not** root the delegate, and a managed `object?` userdata cannot
be turned into an `nint` at all. `CallbackRegistry` is the thing that stays alive: it keeps a strong reference to
the delegates and a `GCHandle` for the userdata, both keyed by a string id, so they can be freed again at exactly
the moment SDL stops calling them.

## What one registration holds

```
CallbackRegistry.Register(id, publicCallback, nativeCallback, userdata)

┌─ CallbackBinding<TPublic, TNative> ────────────────────────────────────────┐
│ Id            "Hint:SDL_HINT_RENDER_VSYNC:6f3a…"   ← the key, mutable      │
│ Public        HintCallback           (user's lambda)   strong ref → alive  │
│ Native        SDL_HintCallbackNative (the wrapper)     strong ref → alive  │
│ Userdata      object?                (user's state)    via GCHandle        │
│ FunctionPtr   0x00007FFA_1C2B0040    ← handed to SDL                       │
│ UserdataPtr   0x0000021D_9F8C1188    ← handed to SDL (GCHandle.ToIntPtr)   │
└────────────────────────────────────────────────────────────────────────────┘
```

Both `Public` and `Native` are stored. `Native` is what SDL was given and what must be passed back to
`SDL.RemoveHintCallback` / `SDL.RemoveEventWatch`; `Public` is what the caller wrote and what a
`RemoveWatch(myFilter)` is matched against.

## Two dictionaries

```
Callbacks   ConcurrentDictionary<string, CallbackBinding>
            "Hint:SDL_HINT_RENDER_VSYNC:6f3a…"        → binding
            "EventWatch:b81c…"                        → binding
            "single:CSDL.SDL_EventFilterNative"       → binding
            "audiostreamget:0x0000021D9F8C0000"       → binding

Singletons  ConcurrentDictionary<Type, string>
            typeof(SDL_EventFilterNative)             → "single:CSDL.SDL_EventFilterNative"
```

`Singletons` only maps the native delegate type to the id its singleton lives under, so `RegisterSingle` can find
and evict the previous one. The binding itself always lives in `Callbacks`.

## Id conventions

The id is how a registration is found again later, so it has to be reconstructible from what the caller has at
removal time. Four shapes are in use:

| shape                        | example                              | used when                                    |
|------------------------------|--------------------------------------|----------------------------------------------|
| `<what>:{Guid}`              | `EventWatch:b81c…`, `FileDialog:9d…` | the caller keeps the id in a field            |
| `<what>:{nativePointer}`     | `iostream:0x21D9F8C0000`, `hittest:{window}` | the id is derivable from the resource |
| `single:{TNative.FullName}`  | `single:CSDL.SDL_EventFilterNative`  | SDL only supports one — `RegisterSingle`      |
| `<parent id>:<slot>`         | `iostream:0x21D…:read`, `…:seek`     | one SDL struct of many function pointers      |

Pointer-derived ids are why `AudioStream` and `IOStream` can unregister without storing anything: the handle is
the id. `IOStreamInterface` and `StorageInterface` suffix that with one slot per function pointer in the SDL
struct (six for `IOStream`, twelve for `Storage`), so they all move together when the parent id is renamed.

## `TPublic, TNative` is part of the key

Every lookup re-checks the pair:

```csharp
binding is CallbackBinding<TPublic, TNative> typed
```

Same id, wrong type pair → `false`, not a bad cast. The consequence worth knowing:

```csharp
CallbackRegistry.Unregister<WrongPublic, WrongNative>(id);   // returns false
                                                             // → GCHandle NOT freed → leak
```

## Register: the ordering that matters

```csharp
// 1. registry first — the delegate must be rooted BEFORE SDL can call it
(IntPtr fn, IntPtr data) = CallbackRegistry.Register(id, callback, native, userdata);

// 2. then hand it to SDL
try {
    SDL.AddHintCallback(Name, native, data).ThrowIfFalse();
} catch {
    CallbackRegistry.Unregister<HintCallback, SDL_HintCallbackNative>(id);   // 3. roll back
    throw;
}
```

And in reverse on the way out — **SDL first, registry second**:

```csharp
SDL.RemoveHintCallback(Name, native, DataPtr);                  // SDL stops calling it
CallbackRegistry.Unregister<HintCallback, SDL_HintCallbackNative>(id);   // now free the GCHandle
```

Freeing the `GCHandle` while SDL can still fire the callback means `GetUserdata` resolves a dead handle inside
the callback. The registry cannot enforce this order — the call sites do.

## Inside the callback: `nint` → `object?`

```csharp
return (userDataPtr, namePtr, oldValuePtr, newValuePtr) => {
    try {
        object? userData = CallbackRegistry.GetUserdata(userDataPtr);   // GCHandle.FromIntPtr(...).Target
        fn(userData, name, oldValue, newValue);
    }
    catch (Exception ex) {
        Log.Error(ex, "Managed callback threw an exception.");   // never let it reach SDL's C stack
    }
};
```

`GetUserData<T>(ptr)` is the same thing with a cast, throwing `InvalidCastException` if the stored type is not
what the caller expects. `IntPtr.Zero` → `null`, never a throw.

## `UpdateId`: renaming a live registration

`Register` refuses a duplicate id, and freeing the old registration first would release its userdata while SDL
could still be calling it. So a replacement is installed under a throwaway id and renamed afterwards:

```
             Callbacks                                 SDL holds
─────────────────────────────────────────────────────────────────────────────
before   "audiostreamget:0x…21D"  → old binding        old fn + old userdata

1. Register(staging)
         "audiostreamget:0x…21D"  → old binding        old fn + old userdata
         "…:pending:4c7e…"        → new binding

2. SDL.SetAudioStreamGetCallback(new)
         (unchanged)                                   new fn + new userdata

3. Unregister(old id)      ← only now is the old userdata safe to free
         "…:pending:4c7e…"        → new binding

4. UpdateId(staging → real)
after    "audiostreamget:0x…21D"  → new binding        new fn + new userdata
```

`UpdateId` moves the binding between keys, rewrites `Binding.Id`, and rolls back into the old key if the insert
races and loses. If it was the active singleton, `Singletons` is repointed too.

`RegisterSingle` does the simpler version of the same thing — evict, then register — because SDL's setter
(`SDL_SetEventFilter`) replaces the old callback atomically rather than running both.

## `TryFindByManagedCallback`: removal by lambda

`Events.RemoveWatch(filter, userdata)` gets the user's delegate, not an id. The registry scans for a binding
whose `Public` is **reference-equal** to it:

```csharp
ReferenceEquals(typed.Public, publicCallback)          // and, if userdata != null,
ReferenceEquals(typed.Userdata, userdata)              // that too
```

Reference equality, so a fresh lambda with identical text does not match — the caller has to hand back the same
delegate instance it registered. This is the only O(n) operation in the registry.

## Threading

Both dictionaries are `ConcurrentDictionary`, but multi-step operations (`RegisterSingle`, `UpdateId`,
evict-then-register) are **not** atomic across steps. Call sites that need that take their own lock — see
`AudioStream.CallbackLock`.

## No teardown hook

There is no `Reset()`. A registration lives until someone unregisters it; a `GCHandle` that is never freed is a
process-lifetime leak. Anything that registers needs a teardown path that unregisters — `Hint.Dispose`,
`Events.RemoveWatch`, `IOStreamInterface`'s unregister-all, and so on.
