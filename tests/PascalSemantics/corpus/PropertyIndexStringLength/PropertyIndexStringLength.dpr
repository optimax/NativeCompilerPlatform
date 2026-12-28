program PropertyIndexStringLength;

{$APPTYPE CONSOLE}

{ A property's index parameter of string[N] (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On
  as dcc64", its probes), each on dcc64 37.0's line: E2029 at the [, the list read on up to the first ], the bracket after
  N, string[Len] a parameter Len without its type (E2067); then "':' expected" at the token after the list, the type
  missing, the property no array property, those errors left out by dcc64's rule for errors close together; a reader read
  on as the property's (property P[S: string[Len]] read GetP;, a property of no type, indexed without an error); a type
  string E2128 "INDEX, READ or WRITE", the specifiers after it the property's, its default; E2132, its class's object
  indexed E2149; a type's name E2128 "READ or WRITE", the property ended there and the type's name, its read and its
  reader's name read as fields' names ("',' or ':' expected", "Type expected" at the end), a property after them read as
  dcc64 reads it (E2004 for Integer, used before in the class); the getter then a field, its implementation E2037, its
  body a procedure's of no parameters (Result E2003), the method unsatisfied (E2065); the property of no reader read,
  E2130. }

type
  TA = class
    function GetP(S: ShortString): Integer;
    property P[S: string[5]]: Integer read GetP;
  end;

  TB = class
    function GetP(S: ShortString): Integer;
    function GetQ: Integer;
    property P[S: string[5]]: Integer read GetP;
    property Q: Integer read GetQ;
  end;

  TD = class
    function GetP(S: ShortString; Len: Integer): Integer;
    property P[S: string[Len]] read GetP;
  end;

  TE = class
    function GetP(S: ShortString): string;
    property P[S: string[5]]: string read GetP; default;
  end;

function TA.GetP(S: ShortString): Integer;
begin
  Result := Length(S);
end;

function TB.GetP(S: ShortString): Integer;
begin
  Result := 1;
end;

function TB.GetQ: Integer;
begin
  Result := 2;
end;

function TD.GetP(S: ShortString; Len: Integer): Integer;
begin
  Result := Len;
end;

function TE.GetP(S: ShortString): string;
begin
  Result := S;
end;

var
  A: TA;
  D: TD;
  E: TE;

begin
  A := TA.Create;
  WriteLn(A.P['abc']);
  D := TD.Create;
  WriteLn(D.P['abc']);
  E := TE.Create;
  WriteLn(E['abc']);
end.
