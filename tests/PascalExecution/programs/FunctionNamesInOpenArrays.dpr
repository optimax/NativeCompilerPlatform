program FunctionNamesInOpenArrays;

{ A function's name in a bracketed list given to an open array of a procedural type, as dcc64 37.0 passes it (TO-DO-PAS
  "Native Pascal: A Function's Name in a Bracketed List Given to an Open Array of Functions"): the function itself, not
  its call, beside a procedural variable's value and a routine's address; of overloads, the one the element type takes
  (TakeFs([GO]) the one without parameters, TakeSs([GO]) the one of an Integer); a method of an object to an array of
  function of object, a function to an array of reference to function; an open array given by value. Of overloads of an
  array of the procedural type and of an array of Integer, the latter takes the name, called (TakeOv([G])). }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TM = function: Integer of object;
  TS = function(N: Integer): Integer;
  TR = reference to function: Integer;

  TC = class
    K: Integer;
    function M: Integer;
    function MO: Integer; overload;
    function MO(N: Integer): Integer; overload;
  end;

function TC.M: Integer; begin Result := K; end;
function TC.MO: Integer; begin Result := K + 1; end;
function TC.MO(N: Integer): Integer; begin Result := K + N; end;

function G: Integer; begin Result := 7; end;
function H: Integer; begin Result := 8; end;
function GO: Integer; overload; begin Result := 9; end;
function GO(N: Integer): Integer; overload; begin Result := N; end;
function Sq(N: Integer): Integer; begin Result := N * N; end;

procedure TakeFs(const A: array of TF);
var
  I: Integer;
begin
  Write(Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]());
  WriteLn;
end;

procedure TakeMs(const A: array of TM);
var
  I: Integer;
begin
  Write('of object ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]());
  WriteLn;
end;

procedure TakeSs(const A: array of TS);
var
  I: Integer;
begin
  Write('of an Integer ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I](I + 3));
  WriteLn;
end;

procedure TakeRs(const A: array of TR);
var
  I: Integer;
begin
  Write('reference ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]());
  WriteLn;
end;

procedure TakeVFs(A: array of TF);
begin
  Write('by value ');
  TakeFs(A);
end;

procedure TakeOv(const A: array of TF); overload;
begin
  WriteLn('array of TF ', Length(A));
end;

procedure TakeOv(const A: array of Integer); overload;
begin
  Write('array of Integer ', Length(A), ':');
  for var I in A do Write(' ', I);
  WriteLn;
end;

var
  C: TC;
  F: TF;
begin
  C := TC.Create;
  C.K := 20;
  F := H;
  TakeFs([G]);
  TakeFs([G, H]);
  TakeFs([G, F, @H]);
  TakeFs([GO]);
  TakeFs([GO, G]);
  TakeVFs([H, G]);
  TakeMs([C.M]);
  TakeMs([C.MO, C.M]);
  TakeSs([Sq, GO]);
  TakeRs([G, GO]);
  TakeOv([G]);
  TakeOv([G, 1]);
  TakeOv([1, G]);
  C.Free;
end.

(* Output:
1: 7
2: 7 8
3: 7 8 8
1: 9
2: 9 7
by value 2: 8 7
of object 1: 20
of object 2: 21 20
of an Integer 2: 9 4
reference 2: 7 9
array of Integer 1: 7
array of Integer 2: 7 1
array of Integer 2: 1 7
*)
