using System;

namespace LokumJam.Game
{
    /// <summary>
    /// Piksel maskeleri için tam Öklid uzaklık dönüşümü (Felzenszwalb ve Huttenlocher, doğrusal zaman).
    /// Lokum şekillerinin yuvarlak köşeleri, kenar eğimi ve gölgesi bu uzaklıklardan hesaplanır.
    /// </summary>
    public static class DistanceField
    {
        const double Infinity = 1e20; // double: float duyarlılığı 1e20 + q² farkını kaybeder

        /// <summary>Her pikselin en yakın <c>true</c> piksele uzaklığı (piksel cinsinden; hedef piksellerde 0).</summary>
        public static float[] DistanceTo(bool[] target, int width, int height)
        {
            var grid = new double[width * height];
            for (int i = 0; i < grid.Length; i++) grid[i] = target[i] ? 0.0 : Infinity;

            int n = Math.Max(width, height);
            var f = new double[n];
            var d = new double[n];
            var v = new int[n];
            var z = new double[n + 1];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++) f[y] = grid[y * width + x];
                Transform1D(f, height, d, v, z);
                for (int y = 0; y < height; y++) grid[y * width + x] = d[y];
            }
            for (int y = 0; y < height; y++)
            {
                Array.Copy(grid, y * width, f, 0, width);
                Transform1D(f, width, d, v, z);
                Array.Copy(d, 0, grid, y * width, width);
            }

            var result = new float[grid.Length];
            for (int i = 0; i < grid.Length; i++) result[i] = (float)Math.Sqrt(grid[i]);
            return result;
        }

        /// <summary>Maskenin tersi.</summary>
        public static bool[] Invert(bool[] mask)
        {
            var result = new bool[mask.Length];
            for (int i = 0; i < mask.Length; i++) result[i] = !mask[i];
            return result;
        }

        // Kare uzaklıkların alt zarfı (lower envelope of parabolas).
        static void Transform1D(double[] f, int n, double[] d, int[] v, double[] z)
        {
            int k = 0;
            v[0] = 0;
            z[0] = -Infinity;
            z[1] = Infinity;
            for (int q = 1; q < n; q++)
            {
                double s = Intersection(f, q, v[k]);
                while (s <= z[k])
                {
                    k--;
                    s = Intersection(f, q, v[k]);
                }
                k++;
                v[k] = q;
                z[k] = s;
                z[k + 1] = Infinity;
            }

            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                double dq = q - v[k];
                d[q] = dq * dq + f[v[k]];
            }
        }

        static double Intersection(double[] f, int q, int p) =>
            ((f[q] + (double)q * q) - (f[p] + (double)p * p)) / (2.0 * q - 2.0 * p);
    }
}
