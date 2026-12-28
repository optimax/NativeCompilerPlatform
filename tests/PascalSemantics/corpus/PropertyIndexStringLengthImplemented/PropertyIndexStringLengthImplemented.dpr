program PropertyIndexStringLengthImplemented;

{$APPTYPE CONSOLE}

{ A method of two parameters or more whose name a field took after a property's index parameter of string[N] (TO-DO-PAS
  "Native Pascal: What dcc64 Reads After a Broken Property Index List", its probes), implemented, each on dcc64 37.0's line:
  E2037 at its parenthesis (on a line of its own, the one after the name), E2070 at its second parameter's name,
  "Declaration expected" at the token after it, left out within 10 columns, the heading's rest and its inline skipped (no
  E1030), its body bound as a procedure's (Result E2003); one of a parameter E2037 alone; the methods unsatisfied (E2065). }

type
  TE = class
    function GetP(S: ShortString; N: Integer): Integer;
    property P[S: string[5]]: Integer read GetP;
  end;

  TF = class
    function GetQ(S: ShortString; N: Integer; M: Byte): Integer;
    property Q[S: string[5]]: Integer read GetQ;
  end;

  TG = class
    function GetR(S: ShortString; N: Integer): Integer;
    property R[S: string[5]]: Integer read GetR;
  end;

  TH = class
    function GetT(S: ShortString; N: Integer): Integer;
    property T[S: string[5]]: Integer read GetT;
  end;

  TJ = class
    function GetU(S: ShortString): Integer;
    property U[S: string[5]]: Integer read GetU;
  end;

function TE.GetP(S: ShortString; N: Integer): Integer;
begin
  Result := N;
end;

function TF.GetQ(S: ShortString; N: Integer; M: Byte): Integer; inline;
var
  L: Integer;
begin
  L := 'a';
end;

function TG.GetR(S: ShortString; N
  : Integer): Integer;
begin
end;

function TH.GetT
  (S: ShortString; N: Integer): Integer;
begin
end;

function TJ.GetU(S: ShortString): Integer;
begin
end;

begin
end.
