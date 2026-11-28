using fyp_Humrah.Services.Authentication.Sessions;
using Microsoft.AspNetCore.WebUtilities;
using Xunit;
namespace HumRah.Tests.Completion;
public class AuthPrimitiveTests
{
    [Fact] public void SecretsHaveAtLeast256BitsAndHashesAreNotRawCredentials()
    {
        string first=TokenSecrets.Create(),second=TokenSecrets.Create();Assert.NotEqual(first,second);
        Assert.Equal(32,WebEncoders.Base64UrlDecode(first).Length);Assert.Equal(32,TokenSecrets.Hash(first)!.Length);
        Assert.Equal(TokenSecrets.Hash(first),TokenSecrets.Hash(first));Assert.NotEqual(first,Convert.ToHexString(TokenSecrets.Hash(first)!));
    }
    [Theory] [InlineData(null)] [InlineData("")] [InlineData("not-a-token")] [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa ")]
    public void InvalidOpaqueSecretsAreRejected(string? input)=>Assert.Null(TokenSecrets.Hash(input));
    [Fact] public void RevocationAbortsOnlyTheTargetSession()
    {
        var registry=new SessionConnections();var a=Guid.NewGuid();var b=Guid.NewGuid();int first=0,other=0;
        registry.Add(a,"one",()=>first++);registry.Add(a,"two",()=>first++);registry.Add(b,"three",()=>other++);
        registry.Revoke(a);registry.Revoke(a);Assert.Equal(2,first);Assert.Equal(0,other);
    }
}
