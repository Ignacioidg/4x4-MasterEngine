namespace MasterEngine4x4.Dominio.Entidades;

public class ComponenteDesgaste
{
    public int Id { get; set; }
    public int VehiculoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public double DesgasteAcumulado { get; set; }
    public double VidaUtilKmEquivalentes { get; set; } = 100000;
    public double KilometrosSeverosAcumulados { get; set; }

    public void AplicarDesgaste(double kilometrosEquivalentes)
    {
        KilometrosSeverosAcumulados += kilometrosEquivalentes;
        DesgasteAcumulado = Math.Min(100.0, (KilometrosSeverosAcumulados / VidaUtilKmEquivalentes) * 100.0);
    }

    public void RevertirDesgaste(double kilometrosEquivalentes)
    {
        KilometrosSeverosAcumulados = Math.Max(0.0, KilometrosSeverosAcumulados - kilometrosEquivalentes);
        DesgasteAcumulado = Math.Min(100.0, (KilometrosSeverosAcumulados / VidaUtilKmEquivalentes) * 100.0);
    }

    public void ReiniciarPorService()
    {
        KilometrosSeverosAcumulados = 0.0;
        DesgasteAcumulado = 0.0;
    }

    public bool RequiereReemplazo() => DesgasteAcumulado >= 80.0;
}
