program StringLengthInParameters;

{ string[N] as a parameter's type, and a parameter followed by more than a semicolon or the list's end (TO-DO-PAS "Native
  Pascal: string[N] in a Parameter List"): dcc64 37.0's E2029 "';', ')' or '=' expected but '[' found", once for a list,
  for a value, var, const and out parameter, several names, String, a default value, an open array's element, a routine's,
  a procedural type's, a method reference type's, a variable's procedural type, a class's method and its implementation,
  an external routine, an anonymous method; AnsiString[5], string(5), an identifier after a type, after a default value,
  after a var parameter without a type; and a routine's or a procedural type's result string[5], "';' expected but '['
  found", after a parameter's too; a var or const parameter after string[N] read as its section. }

{$APPTYPE CONSOLE}

type
  TP1 = procedure(S: string[5]);
  TP2 = function(S: string[5]): Integer;
  TP3 = reference to procedure(S: string[5]);
  TP4 = function: string[5];
  TP5 = reference to function: string[5];
  TP6 = procedure(S: AnsiString[5]);
  TP7 = procedure(S: string(5));
  TP8 = procedure(S: Integer X);
  TP9 = procedure(var X Y);
  TP10 = procedure(S: Integer = 5 X);
  TRef = reference to procedure(S: ShortString);

  TC = class
    procedure M(S: string[5]);
  end;

var
  V: procedure(S: string[5]);

procedure A1(S: string[5]);
begin
end;

procedure A2(var S: string[5]);
begin
end;

procedure A3(const S: string[5]);
begin
end;

procedure A4(out S: string[5]);
begin
end;

procedure A5(X, S: string[5]; I: Integer);
begin
end;

procedure A6(S: String[5]; T: string[6]);
begin
end;

procedure A7(S: string[5] = 'a');
begin
end;

procedure A8(S: array of string[5]);
begin
end;

function F1: string[5];
begin
end;

function F2(S: string[5]): string[5];
begin
end;

function F3(S: string [5]): Integer;
begin
  Result := 0;
end;

procedure A9(S: string[5]; var T: Integer);
begin
end;

procedure A10(S: string[5]; const T: Integer);
begin
end;

procedure TC.M(S: string[5]);
begin
end;

procedure A11(S: string[5]); external 'none.dll';

procedure A12;
var
  R: TRef;
  F: function(S: string[5]): Integer;
begin
  R := procedure(S: string[5]) begin end;
end;

begin
end.
