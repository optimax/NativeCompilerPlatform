program TypeErrors;
{ Types (TO-DO-PAS "Native Pascal: Types and Constant Expressions"): a subrange starting with a real constant (E2029 "Type
  expected but real constant found") and of mixed types (E2010), bounds the wrong way round (E2011) or no constants
  (E2026), an array indexed by a non-ordinal type (E2001) and one of 2 GB (E2100), sets of too many elements (E2028) and
  of Char (W1050), a short string too long (E2056), an enumeration's value of another type (E2010), and a record's
  alignment other than 1, 2, 4, 8 or 16 (E2573) or no constant (E2026), as dcc64 37.0 reports them (TO-DO-PAS "Native
  Pascal: TypeErrors' Diagnostics as dcc64 37.0 Gives Them", its probes). Written for these checks. A variant part's tag
  of a real type, which dcc64 checks erratically, is left out (the Language Reference's section 16, item 73). }

var
  Limit: Integer;

type
  TReals = 1.5..2.5;
  TMixed = 1..'z';
  TBackwards = 10..1;
  TVariable = 1..Limit;
  TByReal = array[Double] of Byte;
  THuge = array[Integer] of Byte;
  TIntegers = set of Integer;
  TNegatives = set of -1..5;
  TChars = set of Char;
  TLong = string[300];
  TOdd = (First = 'a', Second);
  TThree = record A: Byte; end align 3;
  TNotConstant = record A: Byte; end align Limit;

begin
end.
