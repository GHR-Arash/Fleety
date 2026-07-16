namespace Fleety.Web.Development;

public interface IDevelopmentBootstrapService
{
    Task<DevelopmentBootstrapResult> BootstrapAsync(CancellationToken cancellationToken = default);
}
