namespace SistemaContable.Api.Models.Entities;
public sealed class ChatConversacion
{
 public Guid Id { get; set; } = Guid.NewGuid();
 public Guid EmpresaId { get; set; }
 public string Tipo { get; set; } = "Interno";
 public Guid ParticipanteAId { get; set; }
 public Guid? ParticipanteBId { get; set; }
 public long LeidoA { get; set; }
 public long LeidoB { get; set; }
 public long LeidoSoporte { get; set; }
 public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class ChatMensaje
{
 public long Id { get; set; }
 public Guid ConversacionId { get; set; }
 public Guid EmisorId { get; set; }
 public Guid SolicitudId { get; set; }
 public string Texto { get; set; } = "";
 public bool EsSoporte { get; set; }
 public DateTimeOffset CreadoUtc { get; set; } = DateTimeOffset.UtcNow;
}