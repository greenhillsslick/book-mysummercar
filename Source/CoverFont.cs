using System;
using System.Collections.Generic;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Tipografia bitmap 5x7 para dibujar el titulo en la portada 3D de cada libro,
    /// sin depender de fuentes ni de TextMesh.
    /// </summary>
    internal static class CoverFont
    {
        private static readonly Dictionary<char, int[]> Glyphs = BuildGlyphs();

        private static Dictionary<char, int[]> BuildGlyphs()
        {
            Dictionary<char, int[]> g = new Dictionary<char, int[]>();
            g['A'] = new int[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            g['B'] = new int[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E };
            g['C'] = new int[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E };
            g['D'] = new int[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E };
            g['E'] = new int[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F };
            g['F'] = new int[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 };
            g['G'] = new int[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0F };
            g['H'] = new int[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            g['I'] = new int[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E };
            g['J'] = new int[] { 0x07, 0x02, 0x02, 0x02, 0x12, 0x12, 0x0C };
            g['K'] = new int[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 };
            g['L'] = new int[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F };
            g['M'] = new int[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 };
            g['N'] = new int[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 };
            g['O'] = new int[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            g['P'] = new int[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 };
            g['Q'] = new int[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D };
            g['R'] = new int[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 };
            g['S'] = new int[] { 0x0F, 0x10, 0x10, 0x0E, 0x01, 0x01, 0x1E };
            g['T'] = new int[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 };
            g['U'] = new int[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            g['V'] = new int[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 };
            g['W'] = new int[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 };
            g['X'] = new int[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 };
            g['Y'] = new int[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 };
            g['Z'] = new int[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F };
            g['0'] = new int[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E };
            g['1'] = new int[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E };
            g['2'] = new int[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F };
            g['3'] = new int[] { 0x1E, 0x01, 0x01, 0x0E, 0x01, 0x01, 0x1E };
            g['4'] = new int[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 };
            g['5'] = new int[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E };
            g['6'] = new int[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E };
            g['7'] = new int[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 };
            g['8'] = new int[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E };
            g['9'] = new int[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C };
            g[' '] = new int[] { 0, 0, 0, 0, 0, 0, 0 };
            g['.'] = new int[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C };
            g[','] = new int[] { 0x00, 0x00, 0x00, 0x00, 0x0C, 0x0C, 0x08 };
            g['-'] = new int[] { 0x00, 0x00, 0x00, 0x1F, 0x00, 0x00, 0x00 };
            g['_'] = new int[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1F };
            g[':'] = new int[] { 0x00, 0x0C, 0x0C, 0x00, 0x0C, 0x0C, 0x00 };
            g['/'] = new int[] { 0x01, 0x02, 0x02, 0x04, 0x08, 0x08, 0x10 };
            g['('] = new int[] { 0x02, 0x04, 0x08, 0x08, 0x08, 0x04, 0x02 };
            g[')'] = new int[] { 0x08, 0x04, 0x02, 0x02, 0x02, 0x04, 0x08 };
            g['!'] = new int[] { 0x04, 0x04, 0x04, 0x04, 0x04, 0x00, 0x04 };
            g['?'] = new int[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x00, 0x04 };
            g['+'] = new int[] { 0x00, 0x04, 0x04, 0x1F, 0x04, 0x04, 0x00 };
            return g;
        }

        private static char Normalize(char c)
        {
            if (c >= 'a' && c <= 'z') return (char)(c - 32);
            switch (c)
            {
                case '\u00C1': case '\u00C0': case '\u00C2': case '\u00C3': case '\u00C4': return 'A';
                case '\u00E1': case '\u00E0': case '\u00E2': case '\u00E3': case '\u00E4': return 'A';
                case '\u00C9': case '\u00C8': case '\u00CA': case '\u00CB': return 'E';
                case '\u00E9': case '\u00E8': case '\u00EA': case '\u00EB': return 'E';
                case '\u00CD': case '\u00CC': case '\u00CE': case '\u00CF': return 'I';
                case '\u00ED': case '\u00EC': case '\u00EE': case '\u00EF': return 'I';
                case '\u00D3': case '\u00D2': case '\u00D4': case '\u00D5': case '\u00D6': return 'O';
                case '\u00F3': case '\u00F2': case '\u00F4': case '\u00F5': case '\u00F6': return 'O';
                case '\u00DA': case '\u00D9': case '\u00DB': case '\u00DC': return 'U';
                case '\u00FA': case '\u00F9': case '\u00FB': case '\u00FC': return 'U';
                case '\u00D1': case '\u00F1': return 'N';
                case '\u00C7': case '\u00E7': return 'C';
                default: return c;
            }
        }

        internal static int TextWidth(string text, int scale)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return text.Length * 6 * scale - scale;
        }

        /// <summary>Dibuja texto en una textura con origen arriba-izquierda.</summary>
        internal static void DrawText(Texture2D tex, string text, int x, int y, int scale, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            int h = tex.height;
            for (int i = 0; i < text.Length; i++)
            {
                char c = Normalize(text[i]);
                int[] glyph;
                if (!Glyphs.TryGetValue(c, out glyph)) glyph = Glyphs[' '];
                int gx = x + i * 6 * scale;
                for (int row = 0; row < 7; row++)
                {
                    int bits = glyph[row];
                    for (int col = 0; col < 5; col++)
                    {
                        if ((bits & (1 << (4 - col))) == 0) continue;
                        for (int sy = 0; sy < scale; sy++)
                        {
                            int py = y + row * scale + sy;
                            if (py < 0 || py >= h) continue;
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = gx + col * scale + sx;
                                if (px < 0 || px >= tex.width) continue;
                                tex.SetPixel(px, h - 1 - py, color);
                            }
                        }
                    }
                }
            }
        }
    }
}
