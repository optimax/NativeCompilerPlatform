program AnonymousProceduralTypeErrors;

{ A routine given to a procedural type of each kind whose result or parameters' types differ (TO-DO-PAS "Native Pascal:
  E2010's Procedure for a Procedural Type, and a Constant String's Character Given to an Untyped Parameter, as dcc64",
  its probes), on dcc64 37.0's lines: to a type of no name of its own, a variable's, a field's, an element's and a typed
  constant's (function, procedure, function of object, procedure of object), E2010 names the first results' or
  parameters' types that differ, as for a procedural value given to one: 'procedure, untyped pointer or untyped
  parameter' for no result and for an untyped parameter, an open array's elements, another unit's class by its unit;
  an instance method named through its class to a method pointer of its signature names the type 'Procedure of object'
  and the method 'Procedure'. To a named type (procedure, function, of object, reference to) E2010 names the type and the
  routine, 'Procedure' or 'Procedure of object', whatever differs. Written for these checks. }

uses
  System.Classes;

type
  TC = class
    function GiveS: string;
    procedure TakeS(A: string);
    class function ClassGiveS: string;
  end;

  TRec = record
    F: function(A: Integer): Integer;
  end;

  TP = procedure(A: Integer);
  TF = function: Integer;
  TPM = procedure(A: Integer) of object;
  TFM = function: Integer of object;
  TRP = reference to procedure(A: Integer);
  TRF = reference to function: Integer;

function TC.GiveS: string; begin Result := ''; end;
procedure TC.TakeS(A: string); begin end;
class function TC.ClassGiveS: string; begin Result := ''; end;

procedure NoResult; begin end;
function GiveS(A: Integer): string; begin Result := ''; end;
function GiveNoArgS: string; begin Result := ''; end;
procedure TakeS(A: string); begin end;
procedure TakeA(const A: array of string); begin end;
procedure TakeU(var A); begin end;
procedure TakeI(var A: Integer); begin end;
function GiveL(A: string): TList; begin Result := nil; end;

const
  Typed: function(A: Integer): Integer = GiveS;

var
  F0: function: Integer;
  F1: function(A: Integer): Integer;
  P1: procedure(A: Integer);
  PA: procedure(const A: array of Integer);
  PV: procedure(var A: Integer);
  PU: procedure(var A);
  FO: function(A: string): TObject;
  M0: function: Integer of object;
  M1: procedure(A: Integer) of object;
  MS: procedure(A: string) of object;
  R: TRec;
  Elements: array[0..1] of function(A: Integer): Integer;
  NP: TP;
  NF: TF;
  NPM: TPM;
  NFM: TFM;
  NRP: TRP;
  NRF: TRF;
  O: TC;

begin
  F0 := NoResult;
  F0 := GiveNoArgS;
  F1 := GiveS;
  P1 := TakeS;
  P1 := GiveS;
  PA := TakeA;
  PV := TakeU;
  PU := TakeI;
  FO := GiveL;
  M0 := O.GiveS;
  M0 := TC.ClassGiveS;
  M1 := O.TakeS;
  M1 := TC.TakeS;
  MS := TC.TakeS;
  R.F := GiveS;
  Elements[1] := GiveS;
  NP := TakeS;
  NF := GiveNoArgS;
  NPM := O.TakeS;
  NFM := O.GiveS;
  NRP := TakeS;
  NRF := O.GiveS;
end.
