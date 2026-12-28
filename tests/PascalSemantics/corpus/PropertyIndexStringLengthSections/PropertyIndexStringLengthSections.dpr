program PropertyIndexStringLengthSections;

{$APPTYPE CONSOLE}

{ What dcc64 37.0 reads after a property's index parameter of string[N] (TO-DO-PAS "Native Pascal: What dcc64 Still Reads
  Otherwise After a Broken Property Index List", its probes), each on dcc64's line: a method whose name a field took,
  implemented, whose second parameter starts with var, E2037 at its parenthesis (on a line of its own), the var the
  routine's local section ("';' expected but ')' found", "Type expected" at the begin); two functions after the property,
  the fields their parameters and results make E2004 where they are declared, left out within 10 columns of the errors
  before them on their line; a field section after it, its function's E2023 at its name (no E2005 for the field of that
  name); a variable's names followed by a function at the program's level, its parameters the next variable's, "';'
  expected but ')' found" at its closing parenthesis. }

type
  TA = class
    function GetP(S: ShortString; var N: Integer): Integer;
    property P[S: string[5]]: Integer read GetP;
  end;

  TB = class
    function GetQ(S: ShortString; var N: Integer): Integer;
    property Q[S: string[5]]: Integer read GetQ;
  end;

  TC = class
    property P[S: string[5]]: Integer read GetP;
    function GetP(S: ShortString): Integer;
    function GetQ(S: ShortString): Integer;
  end;

  TE = class
    property P[S: string[5]]: Integer read GetP;
    var X function GetP(S: ShortString): Integer;
  end;

function TA.GetP(S: ShortString; var N: Integer): Integer;
begin
  Result := N;
end;

function TB.GetQ
  (
  S
  :
  ShortString
  ;
  var
  N
  :
  Integer
  )
  :
  Integer
  ;
begin
end;

var X function GetP(S: ShortString): Integer;

begin
end.
