using Silk.NET.OpenGL;
using System;
using System.Collections.Generic;

namespace TRW.Games.Pong.UI
{
    internal enum ButtonState
    {
        Normal,
        Hover,
        Pressed
    }

    internal enum MenuStates
    {
        Hidden,
        MainMenu,
        SettingsMenu,
        PauseMenu
    }

    internal class Button
    {
        internal Button(float x, float y, float width, float height, string text, Action onClick)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Text = text;
            OnClick = onClick;
            State = ButtonState.Normal;

            Indices =
            [
                0, 1, 2, // First triangle
                2, 3, 0  // Second triangle
            ];
        }
        internal float X, Y, Width, Height;
        internal string Text;
        internal ButtonState State;
        internal Action OnClick;

        internal float R { get
            {
                var (r, _, _) = GetColor();
                return r;
            }
        }
        internal float G
        {
            get
            {
                var (_, g, _) = GetColor();
                return g;
            }
        }
        internal float B
        {
            get
            {
                var (_, _, b) = GetColor();
                return b;
            }
        }

        private float[] _fontColor = [0f, 0.1f, 0.1f ];

        internal float[] FontColor
        {
            get
            {
                return _fontColor;
            }
            set
            {
                if (value.Length != 3)
                    throw new ArgumentException("FontColor must be an array of 3 floats representing RGB values.");
                _fontColor = value;
            }
        }

        internal float[] Vertices =>
        [
            0f, 0f,
            1f, 0f,
            1f, 1f,
            0f, 1f
        ];
        internal uint[] Indices;

        internal (float R, float G, float B) GetColor()
        {
            return State switch
            {
                ButtonState.Normal => (0.25f, 0.25f, 0.25f),
                ButtonState.Hover => (1f, 1f, 1f),
                ButtonState.Pressed => (0.59f, 0.59f, 0.59f),
                _ => (0.8f, 0.8f, 0.8f)
            };
        }

        internal void Render(GL glContext, uint shaderProgram, uint vao, (int Width, int Height) windowSize)
        {
            GLHelper.DrawQuad(glContext, shaderProgram, vao, X, Y, Width, Height, GetColor(), windowSize);
            GLHelper.DrawText(glContext, shaderProgram, Text, "Verdana", 1f, X + Width / 2, Y + Height / 2, (FontColor[0], FontColor[1], FontColor[2]), Width, Height, windowSize);
        }

        internal bool Contains(float mx, float my)
        {
            return mx >= X && mx <= X + Width && my >= Y && my <= Y + Height;
        }
    }

    internal class Screen
    {
        internal MenuStates ScreenState;
        internal List<Button> Buttons = new();
    }
}
