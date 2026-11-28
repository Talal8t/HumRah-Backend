using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Xunit;
namespace HumRah.Tests.Completion;
public class EndpointInventoryTests
{
    [Fact] public void ExportActualControllerRoutesAndRejectReservedConstrainedParameters()
    {
        var root=new DirectoryInfo(AppContext.BaseDirectory);
        while(root!=null&&!File.Exists(Path.Combine(root.FullName,"fyp_Humrah.slnx")))root=root.Parent;
        Assert.NotNull(root);var rows=new List<string>();
        foreach(var controller in typeof(fyp_Humrah.Controllers.AuthController).Assembly.GetTypes().Where(t=>typeof(ControllerBase).IsAssignableFrom(t)&&!t.IsAbstract))
        foreach(var method in controller.GetMethods(BindingFlags.Instance|BindingFlags.Public))
        foreach(var verb in method.GetCustomAttributes<HttpMethodAttribute>())
        {
            string prefix=controller.GetCustomAttribute<RouteAttribute>()?.Template??"";
            string template=verb.Template??"";
            string route=template.StartsWith('/')||template.StartsWith("~/")?template.TrimStart('~','/'):(prefix+"/"+template).Trim('/');
            route=route.Replace("[controller]",controller.Name.Replace("Controller","")).Replace("[action]",method.Name);
            Assert.DoesNotContain("{action:",route);Assert.DoesNotContain("{controller:",route);
            string request=string.Join(", ",method.GetParameters().Where(p=>p.ParameterType!=typeof(CancellationToken)).Select(p=>p.Name+": "+p.ParameterType.Name));
            foreach(string http in verb.HttpMethods)rows.Add($"| {http} | /{route.Replace("|","&#124;")} | {request} | {controller.Name}.{method.Name} |");
        }
        var document=new StringBuilder("# HumRah API endpoint inventory\n\nGenerated from actual compiled controller attributes. Presence does not prove live verification. Vehicle/auth-completion/journey-sharing routes are unavailable while schema flags are disabled.\n\nExamples and activation contracts: [Completion guide](HUMRAH-COMPLETION.md). Existing requests: [HTTP file](../fyp_Humrah/fyp_Humrah.http).\n\n| Method | Route | Parameters | Source action |\n|---|---|---|---|\n");
        foreach(string row in rows.Distinct().Order())document.AppendLine(row);
        File.WriteAllText(Path.Combine(root!.FullName,"docs","HUMRAH-API-ENDPOINTS.md"),document.ToString());Assert.NotEmpty(rows);
    }
}
