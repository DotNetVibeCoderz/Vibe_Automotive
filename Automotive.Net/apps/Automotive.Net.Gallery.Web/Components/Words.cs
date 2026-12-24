using Automotive.Net.Core;

namespace Automotive.Net.Gallery.Web.Components;

/// <summary>The display language of the page.</summary>
public sealed record Words(string Language)
{
    public string T(string en, string id) => Language == "id" ? id : en;
    public string T(LocalizedText text) => text.Get(Language);
}
