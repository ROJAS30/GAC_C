namespace PROTOTIPO.Models.ViewModel
{
    public class PagoDTO
    {
        public string Residente { get; set; }
        public string Unidad { get; set; }
        public string TipoPago { get; set; }
        public decimal? Monto { get; set; }
        public DateTime? Fecha { get; set; }
        public string Estado { get; set; }
    }
}
