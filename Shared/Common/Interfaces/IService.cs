namespace IPMS.Core.Interfaces;
/// <summary>Generic service contract — IService&lt;T,TDto&gt; demonstrates GENERIC INTERFACE with multiple type params.</summary>
public interface IService<T, TDto> where T : BaseModel
{
    OperationResult<TDto>? GetSummary(int id);
    List<TDto> GetAllSummaries();
}