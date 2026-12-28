program ProceduralErrorOrder;

{ A routine given to a procedural type of another signature, on dcc64 37.0's lines, each the first of these that
  differs, in dcc64's order (TO-DO-PAS "Native Pascal: E2010 for a Method's Procedural Result Assigned"): the calling
  convention (E2009), the result (E2010, naming a method named through a value, by its bare name or a class method
  'Procedure of object', a routine, a static class method and an instance method named through its type 'Procedure'),
  a method against a regular routine (E2009), the parameters' count or modifiers (E2009), an instance method named
  through its type to a method pointer or a reference (E2010 'Procedure'), then the parameters' types (E2010). So a
  method's procedural result assigned to a procedural variable, F := O.GetFF, is the method of another result, E2010
  'Procedure of object', not E2009, assigned and as an argument. A reference to type reports each difference as E2010. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TFunc1 = function(X: Integer): Integer;
  TMFunc0 = function: Integer of object;
  TMProc0 = procedure of object;
  TRefF0 = reference to function: Integer;
  TRefF1 = reference to function(X: Integer): Integer;
  TFoo = class
    procedure MP;
    function MI: Integer;
    function MIX(X: Integer): Integer;
    function MS: string;
    procedure MPV(var X: Integer);
    function MSX(X: Integer): string;
    function MIS(S: string): Integer;
    function MIStd: Integer; stdcall;
    function MSStd: string; stdcall;
    function GetFF: TFunc0;
    function GetPP: TProc0;
    function GetRF: TRefF0;
    class function CGetFF: TFunc0;
    class function SGetFF: TFunc0; static;
    procedure Test;
  end;
  TRec = record
    function RGetFF: TFunc0;
  end;

procedure TFoo.MP; begin end;
function TFoo.MI: Integer; begin Result := 0; end;
function TFoo.MIX(X: Integer): Integer; begin Result := 0; end;
function TFoo.MS: string; begin Result := ''; end;
procedure TFoo.MPV(var X: Integer); begin end;
function TFoo.MSX(X: Integer): string; begin Result := ''; end;
function TFoo.MIS(S: string): Integer; begin Result := 0; end;
function TFoo.MIStd: Integer; begin Result := 0; end;
function TFoo.MSStd: string; begin Result := ''; end;
function TFoo.GetFF: TFunc0; begin Result := nil; end;
function TFoo.GetPP: TProc0; begin Result := nil; end;
function TFoo.GetRF: TRefF0; begin Result := nil; end;
class function TFoo.CGetFF: TFunc0; begin Result := nil; end;
class function TFoo.SGetFF: TFunc0; begin Result := nil; end;
function TRec.RGetFF: TFunc0; begin Result := nil; end;
function SS: string; begin Result := ''; end;
function SIStd: Integer; stdcall; begin Result := 0; end;
function GetFF: TFunc0; begin Result := nil; end;

procedure TakeF(F: TFunc0); begin end;
procedure TakeRF(F: TRefF0); begin end;

var
  O: TFoo;
  Rc: TRec;
  F: TFunc0;
  F1: TFunc1;
  P: TProc0;
  MF: TMFunc0;
  MP: TMProc0;
  RF: TRefF0;
  RF1: TRefF1;

procedure TFoo.Test;
begin
  F := GetFF;
  F := Self.GetFF;
  F := MS;
  F := TFoo.GetFF;
end;

begin
  F := O.GetFF;
  P := O.GetPP;
  F := O.GetRF;
  F := TFoo.CGetFF;
  F := O.CGetFF;
  F := TFoo.SGetFF;
  F := Rc.RGetFF;
  F := GetFF;
  TakeF(O.GetFF);
  TakeRF(O.GetFF);
  F := O.MS;
  P := O.MI;
  F := O.MSX;
  MF := SS;
  F := TFoo.MS;
  F := SIStd;
  F := O.MSStd;
  MF := SIStd;
  MF := TFoo.MSStd;
  F := O.MI;
  F := O.MIX;
  F := TFoo.MI;
  MF := TFoo.MIX;
  MP := TFoo.MPV;
  MF := TFoo.MI;
  RF := TFoo.MI;
  TakeRF(TFoo.MI);
  RF1 := TFoo.MIS;
  RF1 := O.MIS;
  RF := O.MIStd;
  F1 := O.MIS;
  F := TFoo.SGetFF();
  MP := O.MP;
  RF := O.MI;
end.
