namespace ProyectoOdontologia.Tests.Dominio;

using global::CapaAplicacion.Utilidades;

public class LikeHelperTests
{
    [Fact]
    public void EscapeLike_TextoSinEspeciales_RetornaIgual()
    {
        string resultado = LikeHelper.EscapeLike("Gómez");
        Assert.Equal("Gómez", resultado);
    }

    [Fact]
    public void EscapeLike_Porcentaje_EscapaConBarraInvertida()
    {
        string resultado = LikeHelper.EscapeLike("50%");
        Assert.Equal("50\\%", resultado);
    }

    [Fact]
    public void EscapeLike_GuionBajo_EscapaConBarraInvertida()
    {
        string resultado = LikeHelper.EscapeLike("a_b");
        Assert.Equal("a\\_b", resultado);
    }

    [Fact]
    public void EscapeLike_Corchetes_EscapaConBarraInvertida()
    {
        string resultado = LikeHelper.EscapeLike("[test]");
        Assert.Equal("\\[test\\]", resultado);
    }

    [Fact]
    public void EscapeLike_BarraInvertida_EscapaDoble()
    {
        string resultado = LikeHelper.EscapeLike("a\\b");
        Assert.Equal("a\\\\b", resultado);
    }

    [Fact]
    public void EscapeLike_Nulo_RetornaVacio()
    {
        string resultado = LikeHelper.EscapeLike(null!);
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ConstruirPatronLike_Tilde_RetornaPatronConComodines()
    {
        string resultado = LikeHelper.ConstruirPatronLike("Gómez");
        Assert.Equal("%Gómez%", resultado);
    }

    [Fact]
    public void ConstruirPatronLike_Porcentaje_RetornaPatronEscapado()
    {
        string resultado = LikeHelper.ConstruirPatronLike("50%");
        Assert.Equal("%50\\%%", resultado);
    }

    [Fact]
    public void ConstruirPatronLike_GuionBajo_RetornaPatronEscapado()
    {
        string resultado = LikeHelper.ConstruirPatronLike("a_b");
        Assert.Equal("%a\\_b%", resultado);
    }

    [Fact]
    public void ConstruirPatronLike_Corchetes_RetornaPatronEscapado()
    {
        string resultado = LikeHelper.ConstruirPatronLike("[test]");
        Assert.Equal("%\\[test\\]%", resultado);
    }

    [Fact]
    public void ConstruirPatronLike_Nulo_RetornaVacio()
    {
        string resultado = LikeHelper.ConstruirPatronLike(null!);
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ConstruirPatronLike_EspaciosBlanco_RetornaVacio()
    {
        string resultado = LikeHelper.ConstruirPatronLike("   ");
        Assert.Equal(string.Empty, resultado);
    }
}
