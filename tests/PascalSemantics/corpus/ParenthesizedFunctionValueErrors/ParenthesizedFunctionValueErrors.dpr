program ParenthesizedFunctionValueErrors;

{ @(FP) of a procedural value in parentheses is its call, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @(FP) of a
  Function Variable's Procedural Result"): the code of a plain procedural value or a method pointer that call gives (a
  variable's, a field's, a method pointer's and a reference's of such a function type, of defaults only, a method's
  result named through a value called first, a procedural value's call in parentheses), but E2036 where the call gives a
  reference (@(FR)), no procedural value (@(F), @(P)) or none (@(O.GetP), its result called), and E2035 where it needs
  arguments (@(FPX)), on dcc64's lines. The legal cases beside them. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TNotify = procedure of object;
  TRef0 = reference to procedure;
  TGetP = function: TProc0;
  TGetF = function: TFunc0;
  TGetN = function: TNotify;
  TGetR = function: TRef0;
  TGetPX = function(X: Integer): TProc0;
  TGetGP = function: TGetP;
  TGetPD = function(X: Integer = 1): TProc0;
  TMGetP = function: TProc0 of object;
  TRGetP = reference to function: TProc0;
  TFoo = class
    FP: TGetP;
    function GetP: TProc0;
    function GetGP: TGetP;
  end;

function TFoo.GetP: TProc0; begin Result := nil end;
function TFoo.GetGP: TGetP; begin Result := nil end;

var
  FP: TGetP;
  FF: TGetF;
  FN: TGetN;
  FR: TGetR;
  FPX: TGetPX;
  GP: TGetGP;
  FPD: TGetPD;
  MP: TMGetP;
  RP: TRGetP;
  F: TFunc0;
  P: TProc0;
  O: TFoo;
  Ptr: Pointer;
  B: Boolean;

begin
  Ptr := @(FR);
  Ptr := @(FPX);
  Ptr := @(F);
  Ptr := @(P);
  Ptr := @(O.GetP);
  Ptr := Addr((FR));
  Ptr := @(FP);
  Ptr := Addr((FP));
  Ptr := @(FP());
  Ptr := @((FP));
  Ptr := @(FF);
  Ptr := @(FN);
  Ptr := @(MP);
  Ptr := @(RP);
  Ptr := @(O.FP);
  Ptr := @(FPX(1));
  Ptr := @(RP());
  Ptr := @(GP);
  Ptr := @(FPD);
  Ptr := @(O.GetGP);
  Ptr := @(GP()());
  P := @(FP);
  B := @(FP) = @P;
  B := @(FP) = nil;
end.
