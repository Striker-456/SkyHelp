namespace SkyHelp.Services.Security
{
    /// <summary>
    /// Política de contraseñas aplicada en el restablecimiento por enlace temporal.
    /// Reglas exigidas:
    /// - Longitud mínima de 8 caracteres.
    /// - Al menos una letra mayúscula.
    /// - Al menos un número.
    /// - Al menos un carácter especial (símbolo ASCII imprimible).
    /// </summary>
    public static class PasswordPolicy
    {
        public const int LongitudMinima = 8;
        public const int LongitudMaxima = 72; // límite efectivo de BCrypt

        /// <summary>Conjunto de caracteres considerados "especiales".</summary>
        public const string CaracteresEspeciales = "!@#$%^&*()-_=+[]{};:,.<>?/|~`\"'\\";

        /// <summary>Devuelve null si la contraseña es válida; en caso contrario, el mensaje de error.</summary>
        public static string? Validar(string? contrasena)
        {
            if (string.IsNullOrWhiteSpace(contrasena))
                return "La contraseña es obligatoria.";

            if (contrasena.Length < LongitudMinima)
                return $"La contraseña debe tener al menos {LongitudMinima} caracteres.";

            if (contrasena.Length > LongitudMaxima)
                return $"La contraseña no puede superar los {LongitudMaxima} caracteres.";

            if (!contrasena.Any(char.IsUpper))
                return "La contraseña debe contener al menos una letra mayúscula.";

            if (!contrasena.Any(char.IsDigit))
                return "La contraseña debe contener al menos un número.";

            if (!contrasena.Any(c => CaracteresEspeciales.Contains(c)))
                return "La contraseña debe contener al menos un carácter especial (por ejemplo: !@#$%^&*).";

            return null;
        }
    }
}
