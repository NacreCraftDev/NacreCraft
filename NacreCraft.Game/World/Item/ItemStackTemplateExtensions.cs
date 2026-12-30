namespace NacreCraft.Game.World.Items;

//ItemStackTemplateExtensions Game-side conversions between ItemStackTemplate and ItemStack
//The template itself lives in the Network layer so hover events and network codecs can carry it
public static class ItemStackTemplateExtensions
{
    //ToStackTemplate captures a non-empty stack as a template, maps to vanilla ItemStackTemplate.fromStack
    public static ItemStackTemplate FromStack(ItemStack stack) => ToStackTemplate(stack);
    public static ItemStackTemplate ToStackTemplate(this ItemStack stack)
        => new(stack.GetTypeHolder()!, stack.GetCount(), stack.GetComponents().AsPatch());

    //ToNonEmptyStackTemplate rejects empty stacks outright, maps to vanilla ItemStackTemplate.fromNonEmptyStack
    public static ItemStackTemplate FromNonEmptyStack(ItemStack stack) => ToNonEmptyStackTemplate(stack);
    public static ItemStackTemplate ToNonEmptyStackTemplate(this ItemStack stack)
    {
        if (stack.IsEmpty()) throw new InvalidOperationException("Stack must be non-empty");
        return stack.ToStackTemplate();
    }

    //Create materializes a stack from the template, maps to vanilla ItemStackTemplate.create
    public static ItemStack Create(this ItemStackTemplate template)
        => new(template.Item, template.Count, template.Components);
}
