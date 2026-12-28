program FunctionNamesInProceduralLists;

{ A function's name in a bracketed list given to a dynamic array of a procedural type, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: A Function With Parameters Named in a Bracketed List of a Procedural Type"): its call, whatever the
  element type, so that a function of parameters is E2035, one of the element type's own signature too, a method's and
  one given to a reference to type's too, overloads none of which takes no arguments E2250, and one of a default
  parameter E2010 naming the element type and its result's; after another element too, and as a dynamic array's
  argument. A procedure's name is its value there (E2009 where the type does not take it), and an open array's list takes
  a function's name as its value (E2010 'TPN' and 'Procedure'), as an assignment does. }

{$APPTYPE CONSOLE}

type
  TPN = procedure(N: Integer);
  TFN = function(N: Integer): Integer;
  TRN = reference to function(N: Integer): Integer;
  TMN = function(N: Integer): Integer of object;
  TObj = class
    function MH(A, B: Integer): Integer;
  end;

function TObj.MH(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function H3(A, B: Integer): Integer;
begin
  Result := A + B;
end;

function H1(N: Integer): Integer;
begin
  Result := N;
end;

function HO(A, B: Integer): Integer; overload;
begin
  Result := A + B;
end;

function HO(A: string): Integer; overload;
begin
  Result := Length(A);
end;

function HD(A: Integer = 1): Integer;
begin
  Result := A;
end;

procedure P2(A, B: Integer);
begin
end;

procedure TakeN(const A: array of TPN);
begin
end;

procedure TakeDN(A: TArray<TPN>);
begin
end;

var
  AN: TArray<TPN>;
  AFN: TArray<TFN>;
  AR: TArray<TRN>;
  AM: TArray<TMN>;
  O: TObj;
  PN: TPN;
begin
  AN := [H3];
  AN := [H1];
  AFN := [H1];
  AR := [H3];
  AM := [O.MH];
  AN := [HO];
  AN := [HD];
  AFN := [HD];
  AN := [P2];
  AN := [PN, H3];
  TakeDN([H3]);
  TakeN([H3]);
  PN := H3;
end.
