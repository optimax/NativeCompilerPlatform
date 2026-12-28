program ListErrorsAfterFirst;
{ A bracketed list's elements checked after its first E2010, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: A
  List's Elements Checked After Its First E2010", its probes): each later element of a type the first's is not
  compatible with is E2010 too, through dcc64's flood control, which leaves out an error within 10 columns of the one
  before it on its line (['a', V, 1, 2, 3, 4, 5, 6] E2010 for V and for 4); the list is then a set of the first's type,
  which its context checks (S := ['a', I, 'b', 'c', 'd', 'e'] then E2010 'string' and 'Set'). Written for these
  checks. }
{$APPTYPE CONSOLE}

type
  TCharSet = set of AnsiChar;
  TByteSet = set of Byte;

var
  S: string;
  CS: TCharSet;
  BS: TByteSet;
  V, V2: Variant;
  I: Integer;
  D: Double;

begin
  S := ['a', V, 1, 2, 3, 4, 5, 6];
  CS := ['a', V, 1, 2, 3, 4, 5, 6];
  CS := ['a', V, 1, 2, 3];
  CS := ['a', 1, 2, 3, 4, 5, 6];
  CS := ['a', D, 1, 2, 3, 4, 5, 6];
  CS := ['a', 1, V, 2];
  CS := ['a', V, V2, 1];
  CS := ['a', 1, 'b', 2, 'c', 3, 'd', 4];
  CS := ['a', 1..2, 3, 4, 5, 6];
  CS := ['a', I, I, I, I, I, I, I, I];
  BS := [1, 'a', 'b', 'c', 'd', 'e', V];
  CS := ['a', I, 'b', 'c', 'd', 'e'];
  S := ['a', I, 'b', 'c', 'd', 'e'];
  BS := ['a', 1]                 ;
  I := ['a', I]                 ;
  Writeln(S, Ord('a' in CS), Ord(1 in BS));
end.
