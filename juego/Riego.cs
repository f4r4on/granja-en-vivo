using System;

namespace GranjaEnVivo
{
    /// <summary>Cuentas de riego, con las mismas reglas que WateringCan.DoFunction.</summary>
    public static class Riego
    {
        /// <summary>Casillas que moja cada nivel de carga (0 = sin cargar, 5 = encantamiento de alcance).</summary>
        public static readonly int[] Casillas = { 1, 3, 5, 9, 18, 25 };

        /// <summary>Energía por uso: 2 × (carga + 1) − 0,1 × nivel de agricultura.</summary>
        public static double Coste(int carga, int nivelAgricultura, bool eficiente)
        {
            return eficiente ? 0 : Math.Max(0, 2 * (carga + 1) - nivelAgricultura * 0.1);
        }

        /// <summary>Usos seguidos sin llegar a 0 de energía, que es cuando el personaje se agota. −1 = sin límite.</summary>
        public static int Usos(double energia, double coste)
        {
            if (coste <= 0) return -1;
            if (energia <= 0) return 0;
            return Math.Max(0, (int)Math.Ceiling(energia / coste - 1e-6) - 1);
        }
    }
}
