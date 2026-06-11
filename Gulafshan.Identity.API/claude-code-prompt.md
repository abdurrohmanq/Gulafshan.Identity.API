System.FormatException
  HResult=0x80131537
  Message=Guid should contain 32 digits with 4 dashes (xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx).
  Source=System.Private.CoreLib
  StackTrace:
   at System.Guid.GuidResult.SetFailure(ParseFailure failureKind)
   at System.Guid.TryParseExactN[TChar](ReadOnlySpan`1 guidString, GuidResult& result)
   at System.Guid.TryParseGuid[TChar](ReadOnlySpan`1 guidString, GuidResult& result)
   at System.Guid.Parse(ReadOnlySpan`1 input)
   at System.Guid.Parse(String input)
   at Gulafshan.Client.GulafshanClient.<GetCustomerId>d__2.MoveNext()
   at Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate.AuthenticateCommandHandler.<>c__DisplayClass8_0.<<FetchIdentityIdsAsync>g__FetchCustomerIdAsync|0>d.MoveNext() in D:\Program Files\Projects\Dotnet\Startups\Gulafshan.Identity.API\src\Gulafshan.Identity.Application\Features\Auth\Commands\Authenticate\AuthenticateCommandHandler.cs:line 106

  This exception was originally thrown at this call stack:
    [External Code]
    Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate.AuthenticateCommandHandler.FetchIdentityIdsAsync.__FetchCustomerIdAsync|0() in AuthenticateCommandHandler.cs