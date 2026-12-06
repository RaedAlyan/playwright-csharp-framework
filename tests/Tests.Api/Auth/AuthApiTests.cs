using System.Net;
using Allure.NUnit;
using Allure.NUnit.Attributes;
using Framework.Api;
using Framework.Configuration;
using Framework.TestData;

namespace Tests.Api.Auth;

[AllureNUnit]
[AllureFeature("Auth")]
public class AuthApiTests
{
    [Test]
    public async Task Login_WithSeededCustomer_ReturnsToken()
    {
        using var api = new PlaygroundApiClient(PlaygroundSettings.Current);
        var customer = SeededAccounts.Customer;

        var response = await api.Auth.LoginAsync(customer.Email, customer.Password);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Body, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(response.Body!.Token, Is.Not.Empty);
            Assert.That(response.Body.User.Email, Is.EqualTo(customer.Email));
            Assert.That(response.Body.User.Role, Is.EqualTo(customer.Role));
        });
    }
}
