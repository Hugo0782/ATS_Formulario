namespace ATS_Formulario.Models
{
    public class Posicion
    {
        public int Id { get; set; }
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public bool Activa { get; set; }
        public List<Tag> Tags { get; set; } = new List<Tag>();
    }
}