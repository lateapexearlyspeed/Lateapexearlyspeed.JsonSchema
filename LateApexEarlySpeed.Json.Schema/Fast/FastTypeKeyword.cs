using LateApexEarlySpeed.Json.Schema.Keywords;
using System.Text.Json;

namespace LateApexEarlySpeed.Json.Schema.Fast;

internal class FastTypeKeyword : IFastKeyword
{
    private readonly InstanceType[] _instanceTypes;

    public FastTypeKeyword(InstanceType[] instanceTypes)
    {
        _instanceTypes = instanceTypes;
    }

    public bool Validate(JsonElement instance)
    {
        foreach (InstanceType instanceType in _instanceTypes)
        {
            if (TypeKeyword.IsValidAgainstType(instance, instanceType))
            {
                return true;
            }
        }

        return false;
    }
}

internal interface IFastKeyword
{
    bool Validate(JsonElement instance);
}