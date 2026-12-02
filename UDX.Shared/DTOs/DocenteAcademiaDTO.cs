namespace UDX.Shared.DTOs
{
    public class DocenteAcademiaDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string? Foto { get; set; }
        public string? Location { get; set; }
        public string? Credenciales { get; set; }
        public float Calificacion { get; set; }
        public int CantidadResenas { get; set; }
        public bool Verificado { get; set; }
        public string? Disponibilidad { get; set; }
        public List<string> Materias { get; set; } = new();
    }
}
