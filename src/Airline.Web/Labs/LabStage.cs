using System.Reflection;
using Airline.Web.Controllers;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Airline.Web.Labs;

public sealed record LabStage(int Number)
{
    internal string DefaultController => Number switch
    {
        4 => "LabAirports",
        6 => "FlightsApi",
        _ => "Board"
    };

    internal bool Includes(TypeInfo controller) => Number switch
    {
        4 => typeof(ReadDirectoryController).IsAssignableFrom(controller),
        5 => !typeof(ReadDirectoryController).IsAssignableFrom(controller) && controller != typeof(FlightsApiController),
        6 => controller == typeof(FlightsApiController),
        _ => !typeof(ReadDirectoryController).IsAssignableFrom(controller) &&
            controller != typeof(AccountsController) && controller != typeof(UsersController) &&
            controller != typeof(FlightsApiController)
    };
}

internal sealed class StageControllers(LabStage stage) : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var controller in feature.Controllers.Where(type => !stage.Includes(type)).ToArray())
            feature.Controllers.Remove(controller);
}
}
