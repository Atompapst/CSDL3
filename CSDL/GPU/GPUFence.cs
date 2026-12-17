// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

namespace CSDL.GPU {
    /// <summary>
    ///     A submission fence, obtained from
    ///     <see cref="GPUCommandBuffer.SubmitAndAcquireFence()" /> and released by disposing it.
    /// </summary>
    /// <remarks>
    ///     SDL keeps fences in an internal pool and hands the same pointer back out for the next frame,
    ///     so a handle to a released fence would otherwise start resolving to an unrelated, live fence
    ///     one frame later. Disposing retires the slot, which makes that impossible.
    /// </remarks>
    public readonly partial struct GPUFence { }
}
