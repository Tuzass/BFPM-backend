using System.ComponentModel.DataAnnotations;

namespace API.Requests;

public record GetProjectBatchRequest(List<int> IDs);
