namespace CartaoMS.Dominio.Eventos
{
    public class PropostaFalhaEvento
    {
        public Guid ClienteId { get; set; }  
        public string Motivo { get; set; }
        public DateTime DataOcorrencia { get; set; } = DateTime.UtcNow;
    }
}
