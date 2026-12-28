program CaseRangeBoundWarnings;

{ A case label's range beyond its integer selector's type, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: NativeInt
  and NativeUInt Typed as dcc64 Types Them"): W1012 for each bound beyond it, a Byte's, a Word's, an Integer's and a
  Cardinal's, and an 8-byte selector's, which is compared as an Integer, however close the bounds are, where no error
  comes before them. Written for these checks. }

{$APPTYPE CONSOLE}

const
  BIG = 5000000000;

var
  I: Integer;
  B: Byte;
  W: Word;
  C: Cardinal;
  I64: Int64;
  NU: NativeUInt;

begin
  case I of 5000000000..5000000001: ; end;
  case B of 300..400: ; end;
  case I of 4294967296..4294967297: ; end;
  case C of 5000000000..5000000001: ; end;
  case W of 70000..70001: ; end;
  case B of 300..301: ; end;
  case I64 of BIG..BIG: ; end;
  case I of BIG..BIG: ; end;
  case NU of BIG..BIG: ; end;
  case B of -1..-1: ; end;
  case I64 of 1..4294967296: ; end;
  case NU of -5..-1: ; end;
end.
