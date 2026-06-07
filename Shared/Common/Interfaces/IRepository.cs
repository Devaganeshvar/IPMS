namespace IPMS.Core.Interfaces;
/// <summary>Generic repository contract — IRepository&lt;T&gt; demonstrates GENERIC INTERFACE.</summary>
public interface IRepository<T> where T : BaseModel
{
    T? GetById(int id);
    List<T> GetAll();
}