program RoutineNamesInOpenArrays;

{ A routine's name in a bracketed list given to an open array of a procedural type (TO-DO-PAS "Native Pascal: A Function's
  Name in a Bracketed List Given to an Open Array of Functions"), as dcc64 37.0 reports it: the routine, not its call, an
  overload the element type takes; of none, the error an argument's name gets (E2009 for parameter lists that differ, a
  method against a regular procedure; E2010 naming 'Procedure' for another result or a reference to type); a call written
  so, G(), and a value of another type E2010 naming its type; E2251 where two overloads' arrays each take one of the
  name's overloads. A routine's address is an untyped Pointer, which a plain procedural type takes. }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TM = function: Integer of object;
  TS = function(N: Integer): Integer;
  TR = reference to function: Integer;

  TC = class
    function M: Integer;
    function MO: Integer; overload;
    function MO(N: Integer): Integer; overload;
  end;

function TC.M: Integer; begin Result := 1; end;
function TC.MO: Integer; begin Result := 2; end;
function TC.MO(N: Integer): Integer; begin Result := N; end;

function G: Integer; begin Result := 7; end;
function GO: Integer; overload; begin Result := 9; end;
function GO(N: Integer): Integer; overload; begin Result := N; end;
function Sq(N: Integer): Integer; begin Result := N * N; end;
function St: string; begin Result := 's'; end;

procedure TakeFs(const A: array of TF); begin end;
procedure TakeMs(const A: array of TM); begin end;
procedure TakeSs(const A: array of TS); begin end;
procedure TakeRs(const A: array of TR); begin end;
procedure TakeTwo(const A: array of TF); overload; begin WriteLn('TF'); end;
procedure TakeTwo(const A: array of TS); overload; begin WriteLn('TS'); end;
procedure TakeFI(const A: array of TF); overload; begin WriteLn('TF'); end;
procedure TakeFI(const A: array of string); overload; begin WriteLn('string'); end;

var
  C: TC;
begin
  TakeFs([Sq]);
  TakeFs([GO()]);
  TakeFs([G()]);
  TakeFs([C.M]);
  TakeMs([G]);
  TakeMs([C.MO]);
  TakeSs([G]);
  TakeFs([TC.M]);
  TakeRs([C.M, Sq]);
  TakeFs([St]);
  TakeTwo([GO]);
  TakeTwo([G]);
  TakeTwo([Sq]);
  TakeFI([G]);
  TakeFI([St]);
  TakeFs([G, 1]);
  TakeFs([@Sq]);
  TakeFs([Random]);
end.
