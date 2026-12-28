program IsDelimiterIndexes;
{ System.SysUtils' IsDelimiter, as dcc64 37.0's (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses That
  npas's Units Lack", Vcl.Dialogs' TOpenDialog): whether the character at an index is one of the delimiters, False for an
  index outside the string, for no delimiters and for half of a surrogate pair, the delimiters ending at a #0. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  Surrogate: string;
begin
  WriteLn(IsDelimiter('\:', 'C:\x', 2), ' ', IsDelimiter('\:', 'C:\x', 1), ' ', IsDelimiter('\:', 'C:\x', 3));
  WriteLn(IsDelimiter('\:', 'C:\x', 0), ' ', IsDelimiter('\:', 'C:\x', 5), ' ', IsDelimiter('\:', 'C:\x', -1), ' ',
    IsDelimiter('\:', 'C:\x', 4));
  WriteLn(IsDelimiter('', 'C:\x', 2), ' ', IsDelimiter(':', '', 1));
  Surrogate := 'a' + #$D83D + #$DE00 + 'b';
  WriteLn(IsDelimiter(#$D83D + #$DE00, Surrogate, 2), ' ', IsDelimiter(#$D83D + #$DE00, Surrogate, 3), ' ',
    IsDelimiter(#$DE00, Surrogate, 3), ' ', IsDelimiter(#$D83D, Surrogate, 2));
  WriteLn(IsDelimiter('x', 'a' + #0 + 'b', 2), ' ', IsDelimiter('x' + #0 + 'y', 'ay', 2), ' ',
    IsDelimiter('x' + #0 + 'y', 'a' + #0, 2));
  WriteLn(IsDelimiter('.-', 'a.b-c', 2), ' ', IsDelimiter('.-', 'a.b-c', 4), ' ', IsDelimiter('.-', 'a.b-c', 5));
end.

(* Output:
TRUE FALSE TRUE
FALSE FALSE FALSE FALSE
FALSE FALSE
FALSE FALSE FALSE FALSE
TRUE FALSE TRUE
TRUE TRUE FALSE
*)
