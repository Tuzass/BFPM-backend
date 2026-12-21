using System.ComponentModel.DataAnnotations;
using Infrastructure.Enums;
using Infrastructure.Entities;
using Workflow.Enums;

namespace API.Requests;

public class CreateActionRequest
{
    [Required]
    public int UserID {get; set;}

    [Required]
    public int ProjectID {get; set;}

    [Required]
    public ActionType ActionType {get; set;}

    [Required]
    public DomainEntityType TargetType {get; set;}

    [Required]
    public int TargetID {get; set;}

    public DomainEntityType? RelatedEntityType {get; set;}

    public int? RelatedEntityID {get; set;}
    public Change? Change {get; set;} = null!;
}
