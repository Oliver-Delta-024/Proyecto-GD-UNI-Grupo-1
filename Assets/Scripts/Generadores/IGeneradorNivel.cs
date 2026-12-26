// Permite migrar cada nivel sin cambiar las referencias de los demás.
public interface IGeneradorNivel
{
    void IniciarGeneracion();
    void DetenerGeneracion();
    void ActualizarListaDiscos();
    void GuardarDiscos();
    void RestaurarDiscos();
    void LimpiarDiscos();
    void ReanudarDiscos();
    void MostrarOverdriveVisual();
    void OcultarOverdriveVisual();
}
