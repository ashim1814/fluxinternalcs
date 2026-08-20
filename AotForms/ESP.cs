using ClickableTransparentOverlay;
using ImGuiNET;
using System.Numerics;
using System.Security.Cryptography.Xml;
using Vortice;
using static AotForms.WinAPI;
using System.Linq;
using System.Threading;
using System;

namespace AotForms
{
    internal class ESP : ClickableTransparentOverlay.Overlay
    {
        // Cache the Cambria Bold font as ImFontPtr (no pointers)
        private static ImFontPtr _cambriaBoldFont = default;

        private unsafe void EnsureCambriaFontLoaded()
        {
            if (_cambriaBoldFont.NativePtr != null)   // fixed: compare to null
                return;

            string[] fontPaths = {
                "Cambria.ttf",
                "Cambria Bold.ttf",
                @"C:\Windows\Fonts\Cambria.ttf",
                @"C:\Windows\Fonts\Cambria Bold.ttf"
            };

            var io = ImGui.GetIO();
            foreach (var path in fontPaths)
            {
                if (System.IO.File.Exists(path))
                {
                    var font = io.Fonts.AddFontFromFileTTF(path, 30f, null, io.Fonts.GetGlyphRangesDefault());
                    if (font.NativePtr != null)        // fixed: compare to null
                    {
                        _cambriaBoldFont = font;
                        io.Fonts.Build();
                        return;
                    }
                }
            }

            _cambriaBoldFont = default;
        }

        protected override unsafe void Render()
        {
            if (!Core.HaveMatrix) return;
            CreateHandle();

            // Ensure the Cambria Bold font is loaded
            EnsureCambriaFontLoaded();

            string text = "FLUX CORP";
            var windowWidth = Core.Width;
            var windowHeight = Core.Height;

            // Calculate text size using the Cambria font if available, otherwise default
            Vector2 textSize;
            if (_cambriaBoldFont.NativePtr != null)          // AFTER
            {
                ImGui.PushFont(_cambriaBoldFont);
                textSize = ImGui.CalcTextSize(text);
                ImGui.PopFont();
            }
            else
            {
                textSize = ImGui.CalcTextSize(text);
            }

            var textPosX = (windowWidth - textSize.X) / 2;
            var textPosY = 80;
            uint textColor = ImGui.ColorConvertFloat4ToU32(new Vector4(1.0f, 1.0f, 1.0f, 1.0f));
            var drawList = ImGui.GetForegroundDrawList();

            // Draw main text with Cambria Bold if loaded
            if (_cambriaBoldFont.NativePtr != null)          // AFTER
            {
                ImGui.PushFont(_cambriaBoldFont);
                drawList.AddText(new Vector2(textPosX, textPosY), textColor, text);
                ImGui.PopFont();
            }
            else
            {
                // Fallback to default font
                drawList.AddText(new Vector2(textPosX, textPosY), textColor, text);
            }

            int playerCounter = 1;
            int enemyCount = 0;
            var tmp = Core.Entities;

            if (Config.FOVEnabled)
            {
                DrawFOVCircle(Config.AimFov);
            }
            foreach (var entity in tmp.Values)
            {
                if (entity.IsDead || !entity.IsKnown)
                {
                    continue;
                }

                var dist = Vector3.Distance(Core.LocalMainCamera, entity.Head);

                if (dist > Config.espran) continue;
                enemyCount++;
                var headScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Head, Core.Width, Core.Height);

                var bottomScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Root, Core.Width, Core.Height);

                if (headScreenPos.X < 1 || headScreenPos.Y < 1) continue;
                if (bottomScreenPos.X < 1 || bottomScreenPos.Y < 1) continue;

                float CornerHeight = Math.Abs(headScreenPos.Y - bottomScreenPos.Y);
                float CornerWidth = (float)(CornerHeight * 0.65);
                if (Config.ESPLine)
                {
                    uint lineColor;

                    if (entity.IsKnocked)
                    {
                        lineColor = ColorToUint32(Color.Red);
                    }
                    else
                    {
                        lineColor = ColorToUint32(Config.ESPLineColor);
                    }

                    ImGui.GetBackgroundDrawList().AddLine(
                        new Vector2(Core.Width / 2f, 0f),
                        headScreenPos,
                        lineColor,
                        1f
                    );
                }
                if (Config.ESPFillBox)
                {
                    Color topColor = Color.FromArgb((int)(0.1f * 255), Config.ESPFillBoxColor);
                    Color bottomColor = Color.FromArgb((int)(0.75f * 255), Config.ESPFillBoxColor);

                    DrawGradientBox(
                        headScreenPos.X - (CornerWidth / 2),
                        headScreenPos.Y,
                        CornerWidth,
                        CornerHeight,
                        topColor,
                        bottomColor
                    );
                }

                if (Config.ESPBox)
                {
                    uint boxColor = ColorToUint32(Config.ESPBoxColor);
                    DrawBox(headScreenPos.X - (CornerWidth / 2), headScreenPos.Y, CornerWidth, CornerHeight, boxColor, Config.ESPBoxThickness);
                }
                if (Config.ESPSkeleton)
                {
                    DrawSkeleton(entity);
                }

                if (Config.ESPBox2)
                {
                    uint boxColor = ColorToUint32(Config.ESPBoxColor);
                    DrawCorneredBox(headScreenPos.X - (CornerWidth / 2), headScreenPos.Y, CornerWidth, CornerHeight, boxColor, 1f);
                }
                string namefuck = $"";
                float namefuckTextWidths = namefuck.Length * 6f;
                var namePosition = new Vector2(headScreenPos.X - (CornerWidth / 2), headScreenPos.Y - 20);

                string customName = $"Player{playerCounter}";
                playerCounter++;
                var nameText = string.IsNullOrWhiteSpace(entity.Name) ? "FLUX.BOT" : entity.Name;
                var nameSize = ImGui.CalcTextSize($"      {MathF.Round(dist)}M" + nameText);

                if (Config.ESPName)
                {
                    string cleanName = RemoveUnsupportedCharacters(nameText);
                    drawList.AddText(namePosition, ColorToUint32(Color.White), cleanName);
                    Vector2 nameTextSize = ImGui.CalcTextSize(cleanName);
                }

                if (Config.ESPLevel && entity.Level > 0)
                {
                    string levelText = $"Lv. {entity.Level}";
                    Vector2 levelPos = new Vector2(headScreenPos.X - 12, headScreenPos.Y - 30);
                    drawList.AddText(levelPos, ColorToUint32(Color.Cyan), levelText);
                }

                if (Config.ESPDistance)
                {
                    string distanceText = $"{MathF.Round(dist)}m";
                    float estimatedTextWidth = distanceText.Length * 6f;
                    Vector2 distancePosition = new Vector2(bottomScreenPos.X + 1 - (estimatedTextWidth / 2), bottomScreenPos.Y + 5f);
                    ImGui.GetForegroundDrawList().AddText(distancePosition, ColorToUint32(Config.ESPDistanceColor), distanceText);
                }

                if (Config.ESPHealth)
                {
                    DrawHealthBar(entity.Health, 200, headScreenPos.X - (CornerWidth / 2) - 5, headScreenPos.Y, CornerHeight);
                }

                if (Config.ESPWinStreak && entity.WinStreak > 0)
                {
                    string streakText = $"{entity.WinStreak}";
                    Vector2 streakPos = new Vector2(headScreenPos.X - 8, headScreenPos.Y - 45);
                    drawList.AddText(streakPos, ColorToUint32(Color.Orange), streakText);
                }
            }
        }

        public void DrawGlowingBall(Vector2 position, Color color, float radius)
        {
            var drawList = ImGui.GetBackgroundDrawList();
            uint ballColor = ColorToUint32(color);

            for (int i = 0; i < 5; i++)
            {
                float glowRadius = radius + (i * 2);
                float alpha = 1.0f - (i * 0.2f);

                drawList.AddCircleFilled(
                    position,
                    glowRadius,
                    ImGui.ColorConvertFloat4ToU32(new Vector4(color.R / 255f, color.G / 255f, color.B / 255f, alpha)),
                    50
                );
            }

            drawList.AddCircleFilled(position, radius, ballColor, 50);
        }

        private string RemoveUnsupportedCharacters(string input)
        {
            return new string(input.Where(c => c >= 32 && c <= 126).ToArray());
        }

        public void DrawGradientBox(float X, float Y, float W, float H, Color topColor, Color bottomColor)
        {
            var vList = ImGui.GetForegroundDrawList();

            int slices = 50;
            float sliceHeight = H / slices;

            for (int i = 0; i < slices; i++)
            {
                float t = (float)i / slices;
                Color sliceColor = Color.FromArgb(
                    (int)(topColor.A * (1 - t) + bottomColor.A * t),
                    (int)(topColor.R * (1 - t) + bottomColor.R * t),
                    (int)(topColor.G * (1 - t) + bottomColor.G * t),
                    (int)(topColor.B * (1 - t) + bottomColor.B * t)
                );

                uint sliceColorUint = ColorToUint32(sliceColor);

                vList.AddRectFilled(
                    new Vector2(X, Y + i * sliceHeight),
                    new Vector2(X + W, Y + (i + 1) * sliceHeight),
                    sliceColorUint
                );
            }
        }

        private void DrawBox(float X, float Y, float W, float H, uint color, float thickness)
        {
            var drawList = ImGui.GetForegroundDrawList();
            drawList.AddLine(new Vector2(X, Y), new Vector2(X + W, Y), color, thickness);
            drawList.AddLine(new Vector2(X, Y + H), new Vector2(X + W, Y + H), color, thickness);
            drawList.AddLine(new Vector2(X, Y), new Vector2(X, Y + H), color, thickness);
            drawList.AddLine(new Vector2(X + W, Y), new Vector2(X + W, Y + H), color, thickness);
        }

        void DrawESPHeadLine(Vector2 head, Vector2 aim)
        {
            float maxDistance = 200f;

            Vector2 direction = aim - head;
            float distance = direction.Length();

            if (distance > maxDistance)
            {
                direction = Vector2.Normalize(direction) * maxDistance;
                aim = head + direction;
            }

            var drawList = ImGui.GetForegroundDrawList();
            drawList.AddLine(head, aim, ColorToUint32(Config.ESPLineColor), 1f);
        }

        public void DrawCorneredBox(float X, float Y, float W, float H, uint color, float thickness)
        {
            var drawList = ImGui.GetForegroundDrawList();

            float lineW = W / 3;
            float lineH = H / 3;

            drawList.AddLine(new Vector2(X, Y - thickness / 2), new Vector2(X, Y + lineH), color, thickness);
            drawList.AddLine(new Vector2(X - thickness / 2, Y), new Vector2(X + lineW, Y), color, thickness);
            drawList.AddLine(new Vector2(X + W - lineW, Y), new Vector2(X + W + thickness / 2, Y), color, thickness);
            drawList.AddLine(new Vector2(X + W, Y - thickness / 2), new Vector2(X + W, Y + lineH), color, thickness);
            drawList.AddLine(new Vector2(X, Y + H - lineH), new Vector2(X, Y + H + thickness / 2), color, thickness);
            drawList.AddLine(new Vector2(X - thickness / 2, Y + H), new Vector2(X + lineW, Y + H), color, thickness);
            drawList.AddLine(new Vector2(X + W - lineW, Y + H), new Vector2(X + W + thickness / 2, Y + H), color, thickness);
            drawList.AddLine(new Vector2(X + W, Y + H - lineH), new Vector2(X + W, Y + H + thickness / 2), color, thickness);
        }

        private void DrawLine(ImDrawListPtr drawList, Vector2 startPos, Vector2 endPos, uint color)
        {
            if (startPos.X > 0 && startPos.Y > 0 && endPos.X > 0 && endPos.Y > 0)
            {
                drawList.AddLine(startPos, endPos, color, 1f);
            }
        }

        private void DrawSkeleton(Entity entity)
        {
            var drawList = ImGui.GetForegroundDrawList();
            uint lineColor = ColorToUint32(Config.ESPSkeletonColor);
            uint circleColor = ColorToUint32(Color.Red);

            var headScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Head, Core.Width, Core.Height);
            var leftWristScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightWrist, Core.Width, Core.Height);
            var spineScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Spine, Core.Width, Core.Height);
            var hipScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Hip, Core.Width, Core.Height);
            var rootScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.Root, Core.Width, Core.Height);
            var rightCalfScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightCalf, Core.Width, Core.Height);
            var leftCalfScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftCalf, Core.Width, Core.Height);
            var rightFootScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightFoot, Core.Width, Core.Height);
            var leftFootScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftFoot, Core.Width, Core.Height);
            var rightWristScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightWrist, Core.Width, Core.Height);
            var leftHandScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftHand, Core.Width, Core.Height);
            var leftShoulderScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftShoulder, Core.Width, Core.Height);
            var rightShoulderScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightShoulder, Core.Width, Core.Height);
            var rightWristJointScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightWristJoint, Core.Width, Core.Height);
            var leftWristJointScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftWristJoint, Core.Width, Core.Height);
            var leftElbowScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.LeftElbow, Core.Width, Core.Height);
            var rightElbowScreenPos = W2S.WorldToScreen(Core.CameraMatrix, entity.RightElbow, Core.Width, Core.Height);

            DrawLine(drawList, spineScreenPos, rightShoulderScreenPos, lineColor);
            DrawLine(drawList, spineScreenPos, hipScreenPos, lineColor);
            DrawLine(drawList, spineScreenPos, leftShoulderScreenPos, lineColor);
            DrawLine(drawList, leftShoulderScreenPos, rightElbowScreenPos, lineColor);
            DrawLine(drawList, leftElbowScreenPos, rightWristJointScreenPos, lineColor);
            DrawLine(drawList, rightShoulderScreenPos, leftElbowScreenPos, lineColor);
            DrawLine(drawList, hipScreenPos, rightFootScreenPos, lineColor);
            DrawLine(drawList, hipScreenPos, leftFootScreenPos, lineColor);
        }

        public void DrawHealthBar(short health, short maxHealth, float X, float Y, float height)
        {
            var vList = ImGui.GetForegroundDrawList();
            float healthPercentage = (float)health / maxHealth;
            float barHeight = height * healthPercentage;

            vList.AddRectFilled(new Vector2(X, Y), new Vector2(X + 3, Y + height), ColorToUint32(Color.Black));
            vList.AddRectFilled(new Vector2(X, Y + (height - barHeight)), new Vector2(X + 3, Y + height), ColorToUint32(Config.ESPHealthColor));
        }

        public void DrawFOVCircle(float radius)
        {
            var drawList = ImGui.GetBackgroundDrawList();
            var center = new Vector2(Core.Width / 2f, Core.Height / 2f);
            uint color = ColorToUint32(Config.FOVColor);

            drawList.AddCircle(center, radius, color, 0, 1f);
        }

        static uint ColorToUint32(Color color)
        {
            return ImGui.ColorConvertFloat4ToU32(new Vector4(
                (float)(color.R / 255.0),
                (float)(color.G / 255.0),
                (float)(color.B / 255.0),
                (float)(color.A / 255.0)));
        }

        private static Color ColorFromHSV(float hue, float saturation, float value)
        {
            int hi = System.Convert.ToInt32(Math.Floor(hue / 60)) % 6;
            float f = hue / 60 - (float)Math.Floor(hue / 60);
            value *= 255;
            int v = System.Convert.ToInt32(value);
            int p = System.Convert.ToInt32(value * (1 - saturation));
            int q = System.Convert.ToInt32(value * (1 - f * saturation));
            int t = System.Convert.ToInt32(value * (1 - (1 - f) * saturation));

            return hi switch
            {
                0 => Color.FromArgb(255, v, t, p),
                1 => Color.FromArgb(255, q, v, p),
                2 => Color.FromArgb(255, p, v, t),
                3 => Color.FromArgb(255, p, q, v),
                4 => Color.FromArgb(255, t, p, v),
                _ => Color.FromArgb(255, v, p, q),
            };
        }

        void CreateHandle()
        {
            RECT rect;
            GetWindowRect(Core.Handle, out rect);
            int x = rect.Left;
            int y = rect.Top;
            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            ImGui.SetWindowSize(new Vector2((float)width, (float)height));
            Size = new Size(width, height);
            Position = new Point(x, y);
            Core.Width = width;
            Core.Height = height;
        }
    }
}