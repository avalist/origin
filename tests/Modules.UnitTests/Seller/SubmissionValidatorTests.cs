using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.SaveSubmissionDetails;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-009: what can be saved in a draft. Missing parts can, wrong ones cannot.</summary>
public sealed class SubmissionValidatorTests
{
    [Fact]
    public void WrongDetailsAreRefusedAndMissingOnesAreNot()
    {
        var valid = SubmissionSamples.Details;
        (SubmissionDetails Details, string? Problem)[] cases =
        [
            (valid, null),
            (valid with { SellerType = null, RegistrationNumber = " ", LegalName = null, Categories = [], ContactEmail = "", PostalCode = null }, null),
            (valid with { SellerType = "shop", RegistrationNumber = null }, "Details.SellerType seller_type_invalid"),
            // It would be the national ID number of that person.
            (valid with { SellerType = "person" }, "Details.RegistrationNumber registration_number_invalid"),
            (valid with { RegistrationNumber = "12345" }, "Details.RegistrationNumber registration_number_invalid"),
            (valid with { Categories = ["wine"] }, "Details.Categories categories_invalid"),
            (valid with { Categories = null! }, "Details.Categories categories_invalid"),
            (valid with { Roles = ["maker", "maker"] }, "Details.Roles roles_invalid"),
            (valid with { LegalName = "two\nlines" }, "Details.LegalName text_invalid"),
            (valid with { PublicName = new string('n', 201) }, "Details.PublicName text_invalid"),
            (valid with { PostalCode = "1000a" }, "Details.PostalCode postal_code_invalid"),
            (valid with { ContactPhone = "call me" }, "Details.ContactPhone phone_invalid"),
            (valid with { PublicEmail = "nobody" }, "Details.PublicEmail email_invalid"),
            (null!, "Details details_required")
        ];

        foreach (var (details, problem) in cases)
        {
            var errors = new SaveSubmissionDetailsValidator().Validate(new SaveSubmissionDetailsCommand(1, details)).Errors;
            Assert.Equal(problem is null ? [] : [problem], errors.Select(error => $"{error.PropertyName} {error.ErrorCode}"));
        }
    }
}
