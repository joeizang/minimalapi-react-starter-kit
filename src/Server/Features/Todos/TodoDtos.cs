using System.ComponentModel.DataAnnotations;

namespace Server.Features.Todos;

public record TodoCreateRequest([Required, MinLength(1)] string Title);
public record TodoUpdateRequest([Required, MinLength(1)] string Title, bool IsDone);
