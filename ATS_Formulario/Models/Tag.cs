namespace ATS_Formulario.Models
{
    public class Tag
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public int CategoriaId { get; set; }
        public TagCategoria Categoria { get; set; }
    }
}