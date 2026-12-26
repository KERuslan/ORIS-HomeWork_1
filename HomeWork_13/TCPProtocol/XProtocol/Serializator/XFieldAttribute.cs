namespace XProtocol.Serializator;

[AttributeUsage(AttributeTargets.Field)]
public sealed class XFieldAttribute : Attribute
{
    public byte FieldID { get; }

    public XFieldAttribute(byte fieldId)
    {
        FieldID = fieldId;
    }
}
