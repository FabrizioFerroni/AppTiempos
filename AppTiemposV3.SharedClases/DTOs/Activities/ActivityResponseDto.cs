using AppTiemposV3.SharedClases.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
//using Newtonsoft.Json;
using static AppTiemposV3.SharedClases.Utilidades.SanitizeText;

namespace AppTiemposV3.SharedClases.DTOs.Activities;

public class ActivityResponseDto
{
    public Guid Id { get; set; } = Guid.Empty;
    
    public string UrlIndetificator { get; set; } = string.Empty;
    
    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; }
    
    public string StartTime { get; set; }
    
    public string? EndTime { get; set; } = null;
    
    public string Description { get; set; } = string.Empty;
    
    public bool IsLoaded { get; set; } = false;
    
    public string StatusMessage { get; set; } = "En Progreso";

    public string? Comment { get; set; } = null;

    public Etapas Etapa { get; set; } = Etapas.Alta;

    public TimeSpan WorkedTime { get; set; }

    public TimeSpan WorkedTimeAlta { get; set; }

    public TimeSpan WorkedTimeAprobacion { get; set; }

    public TimeSpan WorkedTimeEvaluacion { get; set; }

    public TimeSpan WorkedTimeEjecucion { get; set; }

    public TimeSpan WorkedTimePrueba { get; set; }

    public TimeSpan WorkedTimeImplementacion { get; set; }

    public TimeSpan WorkedTimeValidacion { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    // public TimeSpan? TimeElapsed => EndTime.HasValue ? EndTime.Value - StartTime : null;
    public string? TimeElapsed => EndTime is not null
        ? (TimeOnly.Parse(EndTime) - TimeOnly.Parse(StartTime)).ToString("hh\\:mm")
        : null;

    // Minutos de este registro (hora fin - hora inicio)
    public int? TimeElapsedMinutes => EndTime is not null
        ? (int)Math.Floor((TimeOnly.Parse(EndTime) - TimeOnly.Parse(StartTime)).TotalMinutes)
        : null;

    // Minutos totales trabajados en el requerimiento (todas las etapas)
    public int WorkedTimeMinutes => (int)Math.Floor(WorkedTime.TotalMinutes);
    
    public RequerimentDtoA Requeriment { get; set; } = new RequerimentDtoA();
    
    public UserDtoA Usuario { get; set; } = new UserDtoA();
}

public class RequerimentDtoA
{
    public Guid Id { get; set; }
    
    public string ReqID { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;

    public string Cliente { get; set; } = string.Empty;

    public string StoryPoint { get; set; } = string.Empty;

    public string? Url { get; set; } = string.Empty;

    public string? Descripcion {  get; set; } = string.Empty;
    
    public Estados? Estado { get; set; } = null;

    public Etapas? EtapaActual { get; set; } = null;
        
    public string? ConjuntoCambios { get; set; } = null;
    
    public CategoryDtoRes Category { get; set; } = new CategoryDtoRes();
    
    private int _folderId;
        
    [JsonIgnore]
    public int FolderId
    {
        set => _folderId = value;
    }
        
    public string? FolderPath => _folderId + " - " + ReqID + " - " + SanitizeTitulo(Titulo);
}

public class UserDtoA
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;
}

public class CategoryDtoRes
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
    
    public string Color { get; set; } = string.Empty;
}