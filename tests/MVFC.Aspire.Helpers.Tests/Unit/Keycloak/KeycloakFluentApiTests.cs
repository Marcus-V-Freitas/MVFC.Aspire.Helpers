namespace MVFC.Aspire.Helpers.Tests.Unit.Keycloak;

public class KeycloakFluentApiTests
{
    [Fact]
    public void WithRealm_ShouldProduceIdenticalJsonAsIKeycloakRealmSeed()
    {
        // Arrange
        var legacySeed = new FullTestRealmSeed();
        var legacyJson = KeycloakRealmJsonBuilder.Build(legacySeed);
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var keycloak = builder.AddKeycloak("keycloak")
            .WithRealm("my-app", realm => realm
                .WithEnabled(true)
                .WithRole("admin", "Full access")
                .WithClient("my-api", client => client
                    .WithSecret("api-secret-1234")
                    .WithServiceAccounts()
                    .WithDirectAccessGrants())
                .WithClient("my-spa", client => client
                    .AsPublic()
                    .WithoutAudienceMapper()
                    .WithRedirectUris("https://localhost/*")
                    .WithWebOrigins("https://localhost"))
                .WithGroup("Admins", "admin")
                .WithGroup("NoRoles")
                .WithUser("marcus.admin", "marcus@myapp.com", user => user
                    .WithName("Marcus", "Admin")
                    .WithTemporaryPassword("Admin@123")
                    .WithRealmRoles("admin")
                    .WithEnabled(true))
                .WithUser("minimal", "min@myapp.com"))
            .WithRealm("empty-realm");

        var seeds = keycloak.Resource.Seeds!.ToList();

        // Assert
        seeds.Should().HaveCount(2);

        KeycloakRealmJsonBuilder.Build(seeds[0]).Should().Be(legacyJson);

        var emptyJson = KeycloakRealmJsonBuilder.Build(seeds[1]);
        emptyJson.Should().Be(KeycloakRealmJsonBuilder.Build(new EmptyTestRealmSeed()));
    }

    [Fact]
    public void WithRealm_ShouldOmitUndeclaredListsAsNullNotEmptyArray()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var keycloak = builder.AddKeycloak("keycloak")
            .WithRealm("r", realm => realm
                .WithClient("c", c => c.WithRedirectUris().WithWebOrigins())
                .WithGroup("g")
                .WithUser("u", "u@test.com", u => u.WithRealmRoles()));

        var seed = keycloak.Resource.Seeds!.Single();
        var json = KeycloakRealmJsonBuilder.Build(seed);

        // Assert
        json.Should().NotContain("redirectUris");
        json.Should().NotContain("webOrigins");
        json.Should().NotContain("realmRoles");
    }

    [Fact]
    public void WithSeeds_AfterWithRealm_ShouldReplacePreviousRealms()
    {
        // Arrange
        var replacement = new EmptyTestRealmSeed();
        var builder = DistributedApplication.CreateBuilder();

        // Act
        var keycloak = builder.AddKeycloak("keycloak")
            .WithRealm("first")
            .WithRealm("second")
            .WithSeeds(replacement);

        // Assert
        keycloak.Resource.Seeds.Should().ContainSingle().Which.Should().BeSameAs(replacement);
    }

    [Fact]
    public void FluentMethods_ShouldRejectNullAndBlankArguments()
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder();
        var keycloak = builder.AddKeycloak("keycloak");

        // Act & Assert
        Action nullBuilder = () => KeycloakExtensions.WithRealm(null!, "r");
        nullBuilder.Should().Throw<ArgumentNullException>();

        Action blankRealm = () => keycloak.WithRealm(" ");
        blankRealm.Should().Throw<ArgumentException>();

        Action blankRole = () => keycloak.WithRealm("r", r => r.WithRole(" "));
        blankRole.Should().Throw<ArgumentException>();

        Action blankClient = () => keycloak.WithRealm("r", r => r.WithClient(" "));
        blankClient.Should().Throw<ArgumentException>();

        Action blankSecret = () => keycloak.WithRealm("r", r => r.WithClient("c", c => c.WithSecret(" ")));
        blankSecret.Should().Throw<ArgumentException>();

        Action nullRedirects = () => keycloak.WithRealm("r", r => r.WithClient("c", c => c.WithRedirectUris(null!)));
        nullRedirects.Should().Throw<ArgumentNullException>();

        Action nullOrigins = () => keycloak.WithRealm("r", r => r.WithClient("c", c => c.WithWebOrigins(null!)));
        nullOrigins.Should().Throw<ArgumentNullException>();

        Action blankGroup = () => keycloak.WithRealm("r", r => r.WithGroup(" "));
        blankGroup.Should().Throw<ArgumentException>();

        Action nullGroupRoles = () => keycloak.WithRealm("r", r => r.WithGroup("g", null!));
        nullGroupRoles.Should().Throw<ArgumentNullException>();

        Action blankUser = () => keycloak.WithRealm("r", r => r.WithUser(" ", "u@t.com"));
        blankUser.Should().Throw<ArgumentException>();

        Action blankEmail = () => keycloak.WithRealm("r", r => r.WithUser("u", " "));
        blankEmail.Should().Throw<ArgumentException>();

        Action blankPassword = () => keycloak.WithRealm("r", r => r.WithUser("u", "u@t.com", u => u.WithTemporaryPassword(" ")));
        blankPassword.Should().Throw<ArgumentException>();

        Action nullUserRoles = () => keycloak.WithRealm("r", r => r.WithUser("u", "u@t.com", u => u.WithRealmRoles(null!)));
        nullUserRoles.Should().Throw<ArgumentNullException>();
    }

    private sealed class FullTestRealmSeed : IKeycloakRealmSeed
    {
        public string RealmName => "my-app";
        public bool Enabled => true;

        public IReadOnlyList<KeycloakRoleConfig> Roles =>
        [
            new("admin", "Full access"),
        ];

        public IReadOnlyList<KeycloakClientConfig> Clients =>
        [
            new("my-api", ClientSecret: "api-secret-1234", ServiceAccountsEnabled: true, DirectAccessGrantsEnabled: true),
            new("my-spa", PublicClient: true, AddAudienceMapper: false, RedirectUris: ["https://localhost/*"], WebOrigins: ["https://localhost"]),
        ];

        public IReadOnlyList<KeycloakGroupConfig> Groups =>
        [
            new("Admins", ["admin"]),
            new("NoRoles"),
        ];

        public IReadOnlyList<KeycloakUserConfig> Users =>
        [
            new("marcus.admin", "marcus@myapp.com", TemporaryPassword: "Admin@123", RealmRoles: ["admin"], Enabled: true, FirstName: "Marcus", LastName: "Admin"),
            new("minimal", "min@myapp.com"),
        ];
    }

    private sealed class EmptyTestRealmSeed : IKeycloakRealmSeed
    {
        public string RealmName => "empty-realm";
    }
}
