namespace Origin.Modules.Catalogue.Domain;

/// <summary>
/// Another word that people use for a term, or for the category itself if the field is <c>category</c>. Only a migration
/// changes the list.
/// </summary>
internal sealed record SearchWord(string Category, string Field, string Code, string Word);
