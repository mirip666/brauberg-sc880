using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace SC880.Desktop
{
    internal sealed class ThreeDView : Control
    {
        private const int TexW = 460;
        private const int TexH = 860;
        private const double FovDegrees = 42.0;
        private const double DefaultDistance = 1420.0;
        private const float HalfDepth = 32f;

        private static readonly Rect Btn2DRect = new Rect(126, 212, 72, 32);
        private static readonly Rect BtnResetRect = new Rect(206, 212, 64, 32);
        private static readonly Rect BtnCloseRect = new Rect(278, 212, 56, 32);
        private static readonly Rect PillRect = new Rect(16, 12, 190, 30);

        private readonly CalculatorView source;
        private readonly List<Tri> triangles = new List<Tri>();
        private readonly List<Vec3> outline = new List<Vec3>();
        private readonly RenderTargetBitmap faceTarget;
        private readonly WriteableBitmap faceCopy;
        private readonly int[] texture = new int[TexW * TexH];
        private readonly DispatcherTimer syncTimer;

        private WriteableBitmap output;
        private int[] frame;
        private float[] depth;
        private int outW;
        private int outH;
        private double renderScale = 1.0;
        private float focal = 1f;

        private Quat orientation;
        private double distance = DefaultDistance;
        private bool active;
        private bool textureReady;

        private bool dragging;
        private bool pressingKey;
        private bool moved;
        private Point pressPoint;
        private Point lastPoint;
        private string pressedId;
        private string hoverId;
        private DateTime flashUntil;
        private DateTime hintUntil;

        internal event Action ReturnRequested;
        internal event Action CloseRequested;

        public ThreeDView(CalculatorView source)
        {
            this.source = source;
            Focusable = true;
            ClipToBounds = true;

            faceTarget = new RenderTargetBitmap(new PixelSize(TexW, TexH), new Vector(96, 96));
            faceCopy = new WriteableBitmap(new PixelSize(TexW, TexH), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Premul);

            orientation = Quat.Multiply(
                Quat.FromAxis(new Vec3(0, 1, 0), -18),
                Quat.FromAxis(new Vec3(1, 0, 0), 7)).Normalized();
            BuildGeometry();

            syncTimer = new DispatcherTimer();
            syncTimer.Interval = TimeSpan.FromMilliseconds(90);
            syncTimer.Tick += delegate
            {
                if (!active) return;
                UpdateFaceTexture();
                InvalidateVisual();
            };

            PointerPressed += OnPointerPressed;
            PointerMoved += OnPointerMoved;
            PointerReleased += OnPointerReleased;
            PointerWheelChanged += OnPointerWheelChanged;
            PointerExited += delegate
            {
                if (!dragging)
                {
                    hoverId = null;
                    Cursor = Cursor.Default;
                }
            };
        }

        internal void SetActive(bool value)
        {
            active = value;
            if (active)
            {
                UpdateFaceTexture();
                distance = DefaultDistance;
                hintUntil = DateTime.UtcNow.AddSeconds(12);
                syncTimer.Start();
                InvalidateVisual();
            }
            else
            {
                syncTimer.Stop();
            }
        }

        private void BuildGeometry()
        {
            outline.Clear();
            foreach (Point p in RoundedRect(460, 860, 38, 6))
                outline.Add(new Vec3((float)p.X, (float)p.Y, 0));

            for (int i = 0; i < outline.Count; i++)
            {
                Vec3 a = outline[i];
                Vec3 b = outline[(i + 1) % outline.Count];
                AddTri(new Vec3(0, 0, HalfDepth), a.WithZ(HalfDepth), b.WithZ(HalfDepth),
                    true, 0, new Vec3(0, 0, 1));
                AddTri(new Vec3(0, 0, -HalfDepth), b.WithZ(-HalfDepth), a.WithZ(-HalfDepth),
                    false, ShadeSolid(Rgb(226, 222, 213), new Vec3(0, 0, -1), 0.9), new Vec3(0, 0, -1));

                Vec3 edge = b - a;
                Vec3 normal = new Vec3(edge.Y, -edge.X, 0).Normalized();
                Vec3 mid = (a + b) * 0.5f;
                if (normal.X * mid.X + normal.Y * mid.Y < 0) normal = normal * -1f;
                int sideColor = ShadeSolid(Rgb(207, 202, 192), normal, 1.0);
                AddTri(a.WithZ(-HalfDepth), b.WithZ(-HalfDepth), b.WithZ(HalfDepth),
                    false, sideColor, normal);
                AddTri(a.WithZ(-HalfDepth), b.WithZ(HalfDepth), a.WithZ(HalfDepth),
                    false, sideColor, normal);
            }
        }

        private void AddTri(Vec3 a, Vec3 b, Vec3 c, bool textured, int color, Vec3 normal)
        {
            Tri t = new Tri();
            t.A = a;
            t.B = b;
            t.C = c;
            t.Textured = textured;
            t.Color = color;
            t.Normal = normal;
            triangles.Add(t);
        }

        private static IEnumerable<Point> RoundedRect(double width, double height, double radius, int segments)
        {
            double r = Math.Max(0.1, Math.Min(radius, Math.Min(width, height) / 2.0));
            double hw = width / 2.0;
            double hh = height / 2.0;
            List<Point> points = new List<Point>();
            AddCorner(points, hw - r, -hh + r, r, -90, 0, segments);
            AddCorner(points, hw - r, hh - r, r, 0, 90, segments);
            AddCorner(points, -hw + r, hh - r, r, 90, 180, segments);
            AddCorner(points, -hw + r, -hh + r, r, 180, 270, segments);
            return points;
        }

        private static void AddCorner(List<Point> points, double cx, double cy, double r,
            double startAngle, double endAngle, int segments)
        {
            int n = Math.Max(1, segments);
            for (int i = 0; i <= n; i++)
            {
                double a = (startAngle + (endAngle - startAngle) * i / n) * Math.PI / 180.0;
                points.Add(new Point(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r));
            }
        }

        private void UpdateFaceTexture()
        {
            try
            {
                using (DrawingContext ctx = faceTarget.CreateDrawingContext(true))
                {
                    source.RenderFace(ctx, true);
                }
                using (ILockedFramebuffer fb = faceCopy.Lock())
                {
                    faceTarget.CopyPixels(fb, AlphaFormat.Premul);
                    for (int y = 0; y < TexH; y++)
                        Marshal.Copy(IntPtr.Add(fb.Address, y * fb.RowBytes), texture, y * TexW, TexW);
                }
                textureReady = true;
            }
            catch (Exception ex)
            {
                textureReady = false;
                if (!failureLogged)
                {
                    failureLogged = true;
                    Log("texture failed: " + ex);
                }
            }
        }

        private static bool failureLogged;

        private static void Log(string text)
        {
            try
            {
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sc880-3d.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + Environment.NewLine);
            }
            catch
            {
            }
        }

        public override void Render(DrawingContext ctx)
        {
            base.Render(ctx);
            EnsureOutput();
            if (!textureReady) UpdateFaceTexture();
            DrawScene();

            using (ILockedFramebuffer fb = output.Lock())
            {
                for (int y = 0; y < outH; y++)
                    Marshal.Copy(frame, y * outW, IntPtr.Add(fb.Address, y * fb.RowBytes), outW);
            }

            ctx.DrawImage(output, new Rect(0, 0, Bounds.Width, Bounds.Height));
            DrawOverlay(ctx);
        }

        private void EnsureOutput()
        {
            double scaling = 1.0;
            TopLevel top = TopLevel.GetTopLevel(this);
            if (top != null) scaling = top.RenderScaling;
            scaling = Math.Max(1.0, Math.Min(1.5, scaling));
            int w = Math.Max(1, (int)Math.Round(Bounds.Width * scaling));
            int h = Math.Max(1, (int)Math.Round(Bounds.Height * scaling));
            if (output != null && w == outW && h == outH && Math.Abs(scaling - renderScale) < 0.001)
                return;

            outW = w;
            outH = h;
            renderScale = scaling;
            output = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Opaque);
            frame = new int[w * h];
            depth = new float[w * h];
            focal = (float)(h / (2.0 * Math.Tan(FovDegrees * Math.PI / 360.0)));
        }

        private void DrawScene()
        {
            int bgTop = Rgb(10, 25, 45);
            int bgBottom = Rgb(20, 50, 82);
            for (int y = 0; y < outH; y++)
            {
                int c = LerpColor(bgTop, bgBottom, outH <= 1 ? 0 : (double)y / (outH - 1));
                int offset = y * outW;
                for (int x = 0; x < outW; x++) frame[offset + x] = c;
            }
            Array.Fill(depth, float.MaxValue);

            float cx = outW * 0.5f;
            float cy = outH * 0.5f;
            Vec3 light = new Vec3(0.35f, 0.55f, 0.75f).Normalized();

            for (int i = 0; i < triangles.Count; i++)
            {
                Tri t = triangles[i];
                Vec3 n = Quat.Rotate(orientation, t.Normal);
                if (n.Z <= 0.001f) continue;

                Proj a = Project(t.A, cx, cy);
                Proj b = Project(t.B, cx, cy);
                Proj c = Project(t.C, cx, cy);
                if (a.Z <= 1 || b.Z <= 1 || c.Z <= 1) continue;

                float ndl = n.X * light.X + n.Y * light.Y + n.Z * light.Z;
                if (ndl < 0) ndl = 0;
                float shade = 0.82f + 0.18f * ndl;
                Rasterize(a, b, c, t, shade);
            }
        }

        private Proj Project(Vec3 v, float cx, float cy)
        {
            Vec3 r = Quat.Rotate(orientation, v);
            float z = (float)(distance - r.Z);
            Proj p = new Proj();
            p.Z = z;
            p.InvZ = 1f / z;
            p.X = cx + r.X * focal * p.InvZ;
            p.Y = cy - r.Y * focal * p.InvZ;
            p.U = v.X + 230f;
            p.V = 430f - v.Y;
            return p;
        }

        private void Rasterize(Proj a, Proj b, Proj c, Tri tri, float shade)
        {
            float area = Edge(a.X, a.Y, b.X, b.Y, c.X, c.Y);
            if (Math.Abs(area) < 0.0001f) return;
            float invArea = 1f / area;

            int minX = Math.Max(0, (int)Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))));
            int maxX = Math.Min(outW - 1, (int)Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))));
            int minY = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))));
            int maxY = Math.Min(outH - 1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
            if (minX > maxX || minY > maxY) return;

            for (int y = minY; y <= maxY; y++)
            {
                float py = y + 0.5f;
                int row = y * outW;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float w0 = Edge(b.X, b.Y, c.X, c.Y, px, py) * invArea;
                    if (w0 < 0) continue;
                    float w1 = Edge(c.X, c.Y, a.X, a.Y, px, py) * invArea;
                    if (w1 < 0) continue;
                    float w2 = 1f - w0 - w1;
                    if (w2 < 0) continue;

                    float invZ = w0 * a.InvZ + w1 * b.InvZ + w2 * c.InvZ;
                    if (invZ <= 0) continue;
                    float z = 1f / invZ;
                    int index = row + x;
                    if (z >= depth[index]) continue;

                    if (tri.Textured)
                    {
                        float u = (w0 * a.U * a.InvZ + w1 * b.U * b.InvZ + w2 * c.U * c.InvZ) * z;
                        float v = (w0 * a.V * a.InvZ + w1 * b.V * b.InvZ + w2 * c.V * c.InvZ) * z;
                        int ui = (int)u;
                        int vi = (int)v;
                        if (ui < 0 || ui >= TexW || vi < 0 || vi >= TexH)
                        {
                            continue;
                        }
                        int tex = texture[vi * TexW + ui];
                        int alpha = (tex >> 24) & 255;
                        if (alpha < 8)
                        {
                            continue;
                        }
                        int color = ShadePremul(tex, shade);
                        frame[index] = alpha == 255 ? color : BlendPremul(color, frame[index], alpha);
                        depth[index] = z;
                        continue;
                    }

                    if (!tri.Textured)
                    {
                        frame[index] = tri.Color;
                        depth[index] = z;
                        continue;
                    }
                }
            }
        }

        private static float Edge(float ax, float ay, float bx, float by, float px, float py)
        {
            return (px - ax) * (by - ay) - (py - ay) * (bx - ax);
        }

        private void DrawOverlay(DrawingContext ctx)
        {
            Rect pill = new Rect(16, 12, 190, 30);
            ctx.DrawGeometry(new SolidColorBrush(Color.FromArgb(214, 34, 34, 32)), null,
                Gfx.RoundRectGeometry(pill, 15));
            Gfx.TextLeft(ctx, "BRAUBERG SC-880  \u00b7  3D", Fonts.UiSemi, 12.5,
                Color.FromRgb(246, 243, 235), new Rect(28, 13, 172, 28));

            if (pressedId != null && DateTime.UtcNow < flashUntil)
            {
                DrawPressed(ctx);
            }

            if (DateTime.UtcNow < hintUntil)
            {
                string hint = "\u041a\u043e\u0440\u043f\u0443\u0441 \u2014 \u0432\u0440\u0430\u0449\u0435\u043d\u0438\u0435  \u00b7  \u043a\u043e\u043b\u0435\u0441\u043e \u2014 \u043c\u0430\u0441\u0448\u0442\u0430\u0431  \u00b7  2D, \u0421\u0431\u0440\u043e\u0441 \u0438 \u00d7 \u2014 \u043d\u0430 \u043a\u043e\u0440\u043f\u0443\u0441\u0435";
                FormattedText ft = Gfx.Text(hint, Fonts.Ui, 11.2, Color.FromRgb(225, 221, 212));
                double w = ft.Width + 22;
                double x = (Bounds.Width - w) / 2;
                double y = Bounds.Height - 42;
                ctx.DrawGeometry(new SolidColorBrush(Color.FromArgb(185, 34, 34, 32)), null,
                    Gfx.RoundRectGeometry(new Rect(x, y, w, 26), 13));
                ctx.DrawText(ft, new Point(x + 11, y + 5));
            }
        }

        private void DrawPressed(DrawingContext ctx)
        {
            Rect? found = null;
            if (pressedId == "ui2d") found = Btn2DRect;
            else if (pressedId == "uireset") found = BtnResetRect;
            else if (pressedId == "uiclose") found = BtnCloseRect;
            else
            {
                foreach (CalcKey k in source.Keys)
                {
                    if (k.Id == pressedId)
                    {
                        found = k.Rect;
                        break;
                    }
                }
            }
            if (found == null) return;
            Rect r = found.Value;

            float cx = outW * 0.5f;
            float cy = outH * 0.5f;
            Vec3[] corners =
            {
                new Vec3((float)(r.X - 240), (float)(440 - r.Y), HalfDepth + 0.1f),
                new Vec3((float)(r.Right - 240), (float)(440 - r.Y), HalfDepth + 0.1f),
                new Vec3((float)(r.Right - 240), (float)(440 - r.Bottom), HalfDepth + 0.1f),
                new Vec3((float)(r.X - 240), (float)(440 - r.Bottom), HalfDepth + 0.1f)
            };
            Point[] pts = new Point[4];
            for (int i = 0; i < 4; i++)
            {
                Proj p = Project(corners[i], cx, cy);
                pts[i] = new Point(p.X / renderScale, p.Y / renderScale);
            }
            ctx.DrawGeometry(new SolidColorBrush(Color.FromArgb(60, 0, 0, 0)), null, Gfx.Polygon(pts));
        }

        private void OnPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            Focus();
            if (PillRect.Contains(e.GetPosition(this)))
            {
                Window window = TopLevel.GetTopLevel(this) as Window;
                if (window != null)
                {
                    window.BeginMoveDrag(e);
                    e.Handled = true;
                    return;
                }
            }
            dragging = true;
            moved = false;
            pressPoint = e.GetPosition(this);
            lastPoint = pressPoint;
            pressingKey = false;
            string control = HitControl(pressPoint);
            if (control != null)
            {
                pressingKey = true;
                pressedId = control;
                flashUntil = DateTime.UtcNow.AddMilliseconds(220);
                InvalidateVisual();
            }
            e.Pointer.Capture(this);
            e.Handled = true;
        }

        private string HitControl(Point pointer)
        {
            Point? hit = Unproject(pointer);
            if (hit == null) return null;
            if (Btn2DRect.Contains(hit.Value)) return "ui2d";
            if (BtnResetRect.Contains(hit.Value)) return "uireset";
            if (BtnCloseRect.Contains(hit.Value)) return "uiclose";
            foreach (CalcKey k in source.Keys)
            {
                if (k.Rect.Contains(hit.Value)) return k.Id;
            }
            return null;
        }

        private void OnPointerMoved(object sender, PointerEventArgs e)
        {
            Point p = e.GetPosition(this);
            if (dragging)
            {
                double dx = p.X - lastPoint.X;
                double dy = p.Y - lastPoint.Y;
                lastPoint = p;
                if (!moved && Math.Abs(dx) + Math.Abs(dy) > 3) moved = true;
                if (moved && !pressingKey)
                {
                    RotateBy(dx, dy);
                    Cursor = new Cursor(StandardCursorType.SizeAll);
                    InvalidateVisual();
                }
                e.Handled = true;
                return;
            }

            if (PillRect.Contains(p))
            {
                hoverId = null;
                Cursor = new Cursor(StandardCursorType.SizeAll);
                return;
            }

            string id = HitControl(p);
            if (id != hoverId)
            {
                hoverId = id;
                Cursor = id != null ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
            }
        }

        private void OnPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            if (!dragging) return;
            Point release = e.GetPosition(this);
            bool activate = pressingKey && HitControl(release) == pressedId;
            dragging = false;
            pressingKey = false;
            pressedId = null;
            e.Pointer.Capture(null);
            if (activate)
            {
                HandleClick(release);
            }
            else
            {
                Cursor = Cursor.Default;
                InvalidateVisual();
            }
            e.Handled = true;
        }

        private void OnPointerWheelChanged(object sender, PointerWheelEventArgs e)
        {
            distance *= e.Delta.Y > 0 ? 0.9 : 1.1;
            distance = Math.Max(820, Math.Min(2600, distance));
            InvalidateVisual();
            e.Handled = true;
        }

        private void RotateBy(double dx, double dy)
        {
            Quat qy = Quat.FromAxis(new Vec3(0, 1, 0), dx * 0.38);
            Quat qx = Quat.FromAxis(new Vec3(1, 0, 0), dy * 0.38);
            orientation = Quat.Multiply(Quat.Multiply(qy, qx), orientation).Normalized();
        }

        private void ResetView()
        {
            orientation = Quat.Multiply(
                Quat.FromAxis(new Vec3(0, 1, 0), -18),
                Quat.FromAxis(new Vec3(1, 0, 0), 7)).Normalized();
            distance = DefaultDistance;
            hintUntil = DateTime.UtcNow.AddSeconds(4);
            InvalidateVisual();
        }

        private void HandleClick(Point pointer)
        {
            Point? hit = Unproject(pointer);
            if (hit == null) return;
            Point p = hit.Value;

            if (Btn2DRect.Contains(p))
            {
                flashUntil = DateTime.UtcNow.AddMilliseconds(160);
                pressedId = "ui2d";
                InvalidateVisual();
                if (ReturnRequested != null) ReturnRequested();
                return;
            }
            if (BtnResetRect.Contains(p))
            {
                flashUntil = DateTime.UtcNow.AddMilliseconds(160);
                pressedId = "uireset";
                ResetView();
                return;
            }
            if (BtnCloseRect.Contains(p))
            {
                flashUntil = DateTime.UtcNow.AddMilliseconds(160);
                pressedId = "uiclose";
                InvalidateVisual();
                if (CloseRequested != null) CloseRequested();
                return;
            }

            foreach (CalcKey k in source.Keys)
            {
                if (k.Rect.Contains(p))
                {
                    pressedId = k.Id;
                    flashUntil = DateTime.UtcNow.AddMilliseconds(170);
                    _ = source.PressAtAsync(p);
                    InvalidateVisual();
                    return;
                }
            }

            _ = source.PressAtAsync(p);
            InvalidateVisual();
        }

        private Point? Unproject(Point pointer)
        {
            Vec3 frontNormal = Quat.Rotate(orientation, new Vec3(0, 0, 1));
            if (frontNormal.Z <= 0.05) return null;

            double sx = pointer.X * renderScale;
            double sy = pointer.Y * renderScale;
            double nx = (sx - outW * 0.5) / focal;
            double ny = -(sy - outH * 0.5) / focal;

            Quat inverse = orientation.Conjugate();
            Vec3 origin = Quat.Rotate(inverse, new Vec3(0, 0, (float)distance));
            Vec3 dir = Quat.Rotate(inverse, new Vec3((float)nx, (float)ny, -1f));
            if (Math.Abs(dir.Z) < 1e-6) return null;
            double t = (HalfDepth - origin.Z) / dir.Z;
            if (t <= 0) return null;
            Vec3 hit = origin + dir * (float)t;
            if (hit.X < -230 || hit.X > 230 || hit.Y < -430 || hit.Y > 430) return null;
            return new Point(hit.X + 230, 430 - hit.Y);
        }

        private static int Rgb(int r, int g, int b)
        {
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int ShadeSolid(int color, Vec3 normal, double extra)
        {
            Vec3 light = new Vec3(0.35f, 0.55f, 0.75f).Normalized();
            double ndl = normal.X * light.X + normal.Y * light.Y + normal.Z * light.Z;
            if (ndl < 0) ndl = 0;
            double shade = (0.58 + 0.42 * ndl) * extra;
            return ScaleColor(color, shade);
        }

        private static int ScaleColor(int color, double factor)
        {
            int r = (color >> 16) & 255;
            int g = (color >> 8) & 255;
            int b = color & 255;
            r = (int)Math.Clamp(r * factor, 0, 255);
            g = (int)Math.Clamp(g * factor, 0, 255);
            b = (int)Math.Clamp(b * factor, 0, 255);
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int ShadePremul(int color, double factor)
        {
            int a = (color >> 24) & 255;
            int r = (int)Math.Clamp(((color >> 16) & 255) * factor, 0, 255);
            int g = (int)Math.Clamp(((color >> 8) & 255) * factor, 0, 255);
            int b = (int)Math.Clamp((color & 255) * factor, 0, 255);
            return (a << 24) | (r << 16) | (g << 8) | b;
        }

        private static int BlendPremul(int src, int dst, int alpha)
        {
            int inv = 255 - alpha;
            int r = ((src >> 16) & 255) + (((dst >> 16) & 255) * inv) / 255;
            int g = ((src >> 8) & 255) + (((dst >> 8) & 255) * inv) / 255;
            int b = (src & 255) + ((dst & 255) * inv) / 255;
            r = Math.Min(255, r);
            g = Math.Min(255, g);
            b = Math.Min(255, b);
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int LerpColor(int a, int b, double t)
        {
            int ar = (a >> 16) & 255, ag = (a >> 8) & 255, ab = a & 255;
            int br = (b >> 16) & 255, bg = (b >> 8) & 255, bb = b & 255;
            int r = (int)(ar + (br - ar) * t);
            int g = (int)(ag + (bg - ag) * t);
            int bl = (int)(ab + (bb - ab) * t);
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | bl;
        }

        private struct Tri
        {
            public Vec3 A;
            public Vec3 B;
            public Vec3 C;
            public bool Textured;
            public int Color;
            public Vec3 Normal;
        }

        private struct Proj
        {
            public float X;
            public float Y;
            public float Z;
            public float InvZ;
            public float U;
            public float V;
        }

        private struct Vec3
        {
            public float X;
            public float Y;
            public float Z;

            public Vec3(float x, float y, float z)
            {
                X = x;
                Y = y;
                Z = z;
            }

            public Vec3 WithZ(float z)
            {
                return new Vec3(X, Y, z);
            }

            public float Length()
            {
                return (float)Math.Sqrt(X * X + Y * Y + Z * Z);
            }

            public Vec3 Normalized()
            {
                float len = Length();
                if (len < 1e-6f) return new Vec3(0, 0, 0);
                return new Vec3(X / len, Y / len, Z / len);
            }

            public static Vec3 operator +(Vec3 a, Vec3 b)
            {
                return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
            }

            public static Vec3 operator -(Vec3 a, Vec3 b)
            {
                return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
            }

            public static Vec3 operator *(Vec3 a, float k)
            {
                return new Vec3(a.X * k, a.Y * k, a.Z * k);
            }
        }

        private struct Quat
        {
            public double W;
            public double X;
            public double Y;
            public double Z;

            public Quat(double w, double x, double y, double z)
            {
                W = w;
                X = x;
                Y = y;
                Z = z;
            }

            public static Quat FromAxis(Vec3 axis, double degrees)
            {
                double half = degrees * Math.PI / 360.0;
                double s = Math.Sin(half);
                Vec3 a = axis.Normalized();
                return new Quat(Math.Cos(half), a.X * s, a.Y * s, a.Z * s);
            }

            public Quat Normalized()
            {
                double len = Math.Sqrt(W * W + X * X + Y * Y + Z * Z);
                if (len < 1e-9) return new Quat(1, 0, 0, 0);
                return new Quat(W / len, X / len, Y / len, Z / len);
            }

            public Quat Conjugate()
            {
                return new Quat(W, -X, -Y, -Z);
            }

            public static Quat Multiply(Quat a, Quat b)
            {
                return new Quat(
                    a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z,
                    a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
                    a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
                    a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W);
            }

            public static Vec3 Rotate(Quat q, Vec3 v)
            {
                double tx = 2.0 * (q.Y * v.Z - q.Z * v.Y);
                double ty = 2.0 * (q.Z * v.X - q.X * v.Z);
                double tz = 2.0 * (q.X * v.Y - q.Y * v.X);
                return new Vec3(
                    (float)(v.X + q.W * tx + (q.Y * tz - q.Z * ty)),
                    (float)(v.Y + q.W * ty + (q.Z * tx - q.X * tz)),
                    (float)(v.Z + q.W * tz + (q.X * ty - q.Y * tx)));
            }
        }
    }
}
