// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Threading.Tasks;
using CSDL.Video;

namespace CSDL3.Tests.Video {
    /// <summary>
    /// Regression tests for the Cohen-Sutherland line clipping loop, which used to cycle forever
    /// when rounding near a rect corner pushed a clipped point back outside an edge.
    /// </summary>
    public sealed class RectLineIntersectionTests {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        /// <summary>Runs <paramref name="work"/> on a worker so an infinite loop fails the test instead of hanging it.</summary>
        private static void RunWithTimeout(Action work) {
            Task task = Task.Factory.StartNew(work, TaskCreationOptions.LongRunning);
            Assert.True(task.Wait(Timeout), "Line clipping did not terminate (infinite loop).");
            task.GetAwaiter().GetResult(); // surface assertion failures from the worker
        }

        private static bool ClipInt(Rect rect, ref int x1, ref int y1, ref int x2, ref int y2)
            => Rect.GetRectAndLineIntersection(in rect, ref x1, ref y1, ref x2, ref y2);

        // ---------- Rect (int) ----------

        [Fact]
        public void Rect_LineFullyInside_IsUnchanged() {
            int x1 = 2, y1 = 2, x2 = 8, y2 = 8;
            Assert.True(ClipInt(new Rect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
            Assert.Equal((2, 2, 8, 8), (x1, y1, x2, y2));
        }

        [Fact]
        public void Rect_LineFullyOutside_ReturnsFalse() {
            int x1 = -5, y1 = -5, x2 = -1, y2 = 20;
            Assert.False(ClipInt(new Rect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
        }

        [Fact]
        public void Rect_DiagonalThroughRect_IsClippedToEdges() {
            int x1 = -10, y1 = -10, x2 = 20, y2 = 20;
            Assert.True(ClipInt(new Rect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
            Assert.Equal((0, 0, 9, 9), (x1, y1, x2, y2));
        }

        [Fact]
        public void Rect_LineMissingCorner_ReturnsFalse() {
            // Passes diagonally just outside the top-left corner.
            int x1 = -10, y1 = 5, x2 = 5, y2 = -10;
            Assert.False(ClipInt(new Rect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
        }

        [Fact]
        public void Rect_LinesNearCorners_Terminate() {
            RunWithTimeout(() => {
                var rect = new Rect(0, 0, 10, 10);
                // Steep and shallow lines whose clip points land at / next to every corner.
                int[] coords = { -1000, -101, -100, -11, -10, -2, -1, 0, 1, 8, 9, 10, 11, 100, 101, 1000 };
                foreach (int ax in coords)
                foreach (int ay in coords)
                foreach (int bx in coords)
                foreach (int by in coords) {
                    int x1 = ax, y1 = ay, x2 = bx, y2 = by;
                    ClipInt(rect, ref x1, ref y1, ref x2, ref y2);
                }
            });
        }

        [Fact]
        public void Rect_Sweep_ResultStaysInsideRectAndOriginalSegment() {
            RunWithTimeout(() => {
                var rect = new Rect(3, 4, 7, 5); // inclusive bounds: x 3..9, y 4..8
                for (int ax = -12; ax <= 20; ax += 3)
                for (int ay = -12; ay <= 20; ay += 3)
                for (int bx = -12; bx <= 20; bx++)
                for (int by = -12; by <= 20; by++) {
                    int x1 = ax, y1 = ay, x2 = bx, y2 = by;
                    if (!ClipInt(rect, ref x1, ref y1, ref x2, ref y2)) continue;

                    Assert.InRange(x1, 3, 9);
                    Assert.InRange(x2, 3, 9);
                    Assert.InRange(y1, 4, 8);
                    Assert.InRange(y2, 4, 8);
                    Assert.InRange(x1, Math.Min(ax, bx), Math.Max(ax, bx));
                    Assert.InRange(x2, Math.Min(ax, bx), Math.Max(ax, bx));
                    Assert.InRange(y1, Math.Min(ay, by), Math.Max(ay, by));
                    Assert.InRange(y2, Math.Min(ay, by), Math.Max(ay, by));
                }
            });
        }

        [Fact]
        public void Rect_GetIntersection_Wrapper_Terminates() {
            RunWithTimeout(() => {
                var rect = new Rect(0, 0, 10, 10);
                Assert.True(rect.GetIntersection(new Line(-5.4f, -5.4f, 15.6f, 15.6f), out Line res));
                Assert.InRange(res.X1, 0f, 9f);
                Assert.InRange(res.Y2, 0f, 9f);
            });
        }

        // ---------- FRect (float) ----------

        [Fact]
        public void FRect_LineFullyInside_IsUnchanged() {
            float x1 = 2, y1 = 2, x2 = 8, y2 = 8;
            Assert.True(FRect.GetRectAndLineIntersection(new FRect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
            Assert.Equal((2f, 2f, 8f, 8f), (x1, y1, x2, y2));
        }

        [Fact]
        public void FRect_DiagonalThroughRect_IsClippedToEdges() {
            float x1 = -10, y1 = -10, x2 = 20, y2 = 20;
            Assert.True(FRect.GetRectAndLineIntersection(new FRect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
            Assert.Equal(0f, x1, 3);
            Assert.Equal(0f, y1, 3);
            Assert.Equal(10f, x2, 3);
            Assert.Equal(10f, y2, 3);
        }

        [Fact]
        public void FRect_LineFullyOutside_ReturnsFalse() {
            float x1 = -5, y1 = -5, x2 = -1, y2 = 20;
            Assert.False(FRect.GetRectAndLineIntersection(new FRect(0, 0, 10, 10), ref x1, ref y1, ref x2, ref y2));
        }

        [Fact]
        public void FRect_RandomLines_TerminateAndStayInside() {
            RunWithTimeout(() => {
                var rng = new Random(12345);
                var rect = new FRect(-3.3f, 7.7f, 100.1f, 50.05f);
                float left = rect.X, right = rect.X + rect.W, top = rect.Y, bottom = rect.Y + rect.H;
                const float eps = 1e-3f;

                for (int i = 0; i < 2_000_000; i++) {
                    // Mix of moderate and extreme magnitudes to provoke rounding near corners.
                    float scale = (i % 4) switch { 0 => 10f, 1 => 200f, 2 => 1e4f, _ => 1e6f };
                    float x1 = (float)(rng.NextDouble() * 2 - 1) * scale, y1 = (float)(rng.NextDouble() * 2 - 1) * scale;
                    float x2 = (float)(rng.NextDouble() * 2 - 1) * scale, y2 = (float)(rng.NextDouble() * 2 - 1) * scale;
                    float ox1 = x1, oy1 = y1, ox2 = x2, oy2 = y2;

                    if (!FRect.GetRectAndLineIntersection(rect, ref x1, ref y1, ref x2, ref y2)) continue;

                    Assert.InRange(x1, left - eps, right + eps);
                    Assert.InRange(x2, left - eps, right + eps);
                    Assert.InRange(y1, top - eps, bottom + eps);
                    Assert.InRange(y2, top - eps, bottom + eps);
                    Assert.InRange(x1, Math.Min(ox1, ox2), Math.Max(ox1, ox2));
                    Assert.InRange(x2, Math.Min(ox1, ox2), Math.Max(ox1, ox2));
                    Assert.InRange(y1, Math.Min(oy1, oy2), Math.Max(oy1, oy2));
                    Assert.InRange(y2, Math.Min(oy1, oy2), Math.Max(oy1, oy2));
                }
            });
        }

        [Fact]
        public void FRect_LinesNearCorners_Terminate() {
            RunWithTimeout(() => {
                var rect = new FRect(0, 0, 10, 10);
                float[] coords = { -1e6f, -100.1f, -10f, -0.1f, 0f, 0.1f, 9.9f, 10f, 10.1f, 100.1f, 1e6f };
                foreach (float ax in coords)
                foreach (float ay in coords)
                foreach (float bx in coords)
                foreach (float by in coords) {
                    float x1 = ax, y1 = ay, x2 = bx, y2 = by;
                    FRect.GetRectAndLineIntersection(rect, ref x1, ref y1, ref x2, ref y2);
                }
            });
        }
    }
}
