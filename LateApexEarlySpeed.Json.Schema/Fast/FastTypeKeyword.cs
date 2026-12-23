using LateApexEarlySpeed.Json.Schema.Keywords;
using System.Text.Json;

namespace LateApexEarlySpeed.Json.Schema.Fast;

internal class FastTypeKeyword : IFastKeyword
{
    private readonly AllowedInstanceTypes _allowedInstanceTypes;

    public FastTypeKeyword(InstanceType[] instanceTypes)
    {
        _allowedInstanceTypes = new AllowedInstanceTypes(instanceTypes);
    }

    public bool Validate(JsonElement instance)
    {
        return _allowedInstanceTypes.IsValidType(instance);
    }
}

internal interface IFastKeyword
{
    bool Validate(JsonElement instance);
}