program CharArrayErrors;
{ Arrays of characters as pointers, strings and Write's arguments, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
  Zero-Based Character Arrays as Null-Terminated Strings", "Native Pascal: Character Arrays Assigned to a String as
  dcc64"): one not zero-based, or of two indexes, where a pointer is expected, and one of Char where a PAnsiChar is, are
  E2010, one not zero-based E2054 in Write; any array of one index is a string's value, one of AnsiChar with W1057. }

var
  FromOne: array[1..8] of Char;
  Square: array[0..3, 0..3] of Char;
  Wide: array[0..7] of Char;
  Narrow: array[0..7] of AnsiChar;
  P: PChar;
  A: PAnsiChar;
  S: string;

begin
  P := FromOne;
  S := FromOne;
  WriteLn(FromOne);
  P := Square;
  A := Wide;
  P := Narrow;
  P := Wide;
  A := Narrow;
  S := Wide;
  S := Narrow;
  WriteLn(Wide, Narrow);
end.
