namespace CapaAplicacion.Utilidades;

using System.Text;

public static class LikeHelper
{
    private const char CaractereEscape = '\\';

    public static string EscapeLike(string texto)
    {
        if (texto == null)
        {
            return string.Empty;
        }

        StringBuilder resultado = new StringBuilder();

        foreach (char caracter in texto)
        {
            if (caracter == CaractereEscape)
            {
                resultado.Append(CaractereEscape);
                resultado.Append(CaractereEscape);
            }
            else if (caracter == '[')
            {
                resultado.Append(CaractereEscape);
                resultado.Append('[');
            }
            else if (caracter == ']')
            {
                resultado.Append(CaractereEscape);
                resultado.Append(']');
            }
            else if (caracter == '%')
            {
                resultado.Append(CaractereEscape);
                resultado.Append('%');
            }
            else if (caracter == '_')
            {
                resultado.Append(CaractereEscape);
                resultado.Append('_');
            }
            else
            {
                resultado.Append(caracter);
            }
        }

        return resultado.ToString();
    }

    public static string ConstruirPatronLike(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        string limpio = texto.Trim();
        string escapado = EscapeLike(limpio);
        return "%" + escapado + "%";
    }
}
