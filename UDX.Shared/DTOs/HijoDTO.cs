namespace UDX.Shared.DTOs
{
    public class HijoDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Grade { get; set; } = "";
        public int ParentId { get; set; }
    }

    public class HijoCrearDTO
    {
        public string Name { get; set; } = "";
        public string Grade { get; set; } = "";
    }

    public class HijoActualizarDTO
    {
        public string Name { get; set; } = "";
        public string Grade { get; set; } = "";
    }
}
