program ParenthesizedFunctionValues;
{ @(FP) and Addr((FP)) of a procedural value in parentheses whose call gives a plain procedural value or a method pointer,
  as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @(FP) of a Function Variable's Procedural Result"): FP called once
  without arguments, a default given, and the code its result holds; a variable's, a field's, a method pointer's and a
  reference's of such a function type; compared with a routine's address, with @P and with nil, kept in a Pointer and
  called back, given to a procedural variable. A method's result named through a value is called first, as wherever it
  gives a value, and then that result (@(O.GetGP), @(O.GetFP())); a procedural value's call in parentheses gives its
  result's code, not called again (@(FP()), @(GP()), @(FPX(3)), @(RP())), and @(GP()()) calls both. }
type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TNotify = procedure of object;
  TGetP = function: TProc0;
  TGetF = function: TFunc0;
  TGetN = function: TNotify;
  TGetPX = function(X: Integer): TProc0;
  TGetGP = function: TGetP;
  TGetPD = function(X: Integer = 1): TProc0;
  TMGetP = function: TProc0 of object;
  TRGetP = reference to function: TProc0;
  TFoo = class
    FP: TGetP;
    procedure Click;
    function MGetP: TProc0;
    function GetGP: TGetP;
    function GetFP: TGetP;
  end;

var
  Held: TProc0;
  O: TFoo;

procedure Show; begin WriteLn('Show') end;
procedure Other; begin WriteLn('Other') end;
function Seven: Integer; begin WriteLn('Seven'); Result := 7 end;
function GetP: TProc0; begin WriteLn('GetP'); Result := Held end;
function GetF: TFunc0; begin WriteLn('GetF'); Result := Seven end;
function GetN: TNotify; begin WriteLn('GetN'); Result := O.Click end;
function GetPX(X: Integer): TProc0; begin WriteLn('GetPX ', X); Result := Other end;
function GetGPf: TGetP; begin WriteLn('GetGPf'); Result := GetP end;
function GetPD(X: Integer = 1): TProc0; begin WriteLn('GetPD ', X); Result := Show end;
procedure TFoo.Click; begin WriteLn('Click') end;
function TFoo.MGetP: TProc0; begin WriteLn('TFoo.MGetP'); Result := Show end;
function TFoo.GetGP: TGetP; begin WriteLn('TFoo.GetGP'); Result := GetP end;
function TFoo.GetFP: TGetP; begin WriteLn('TFoo.GetFP'); Result := GetP end;

var
  FP: TGetP;
  FF: TGetF;
  FN: TGetN;
  FPX: TGetPX;
  GP: TGetGP;
  FPD: TGetPD;
  MP: TMGetP;
  RP: TRGetP;
  Ptr: Pointer;
  P: TProc0;

begin
  O := TFoo.Create;
  Held := Show;
  FP := GetP;
  Ptr := @(FP);
  WriteLn(Ptr = @Show);
  TProc0(Ptr)();
  WriteLn(Addr((FP)) = @Show);
  WriteLn(@(FP()) = @Show);
  WriteLn(@((FP)) = @Show);
  Held := nil;
  WriteLn(@(FP) = nil);
  Held := Other;
  P := @(FP);
  P;
  WriteLn(@P = @Other);
  WriteLn(@(FP) = @P);
  FF := GetF;
  Ptr := @(FF);
  WriteLn(Ptr = @Seven);
  WriteLn(TFunc0(Ptr)());
  FN := GetN;
  WriteLn(@(FN) = @TFoo.Click);
  FPX := GetPX;
  WriteLn(@(FPX(3)) = @Other);
  MP := O.MGetP;
  WriteLn(@(MP) = @Show);
  RP := function: TProc0 begin WriteLn('Anon'); Result := Other end;
  WriteLn(@(RP) = @Other);
  WriteLn(@(RP()) = @Other);
  O.FP := GetP;
  WriteLn(@(O.FP) = @Other);
  WriteLn(@(FP) = @(FP));
  Held := Show;
  GP := GetGPf;
  Ptr := @(GP);
  WriteLn(Ptr = @GetP, ' ', Ptr = @Show);
  FPD := GetPD;
  WriteLn(@(FPD) = @Show);
  Ptr := @(O.GetGP);
  WriteLn(Ptr = @GetP, ' ', Ptr = @Show);
  Ptr := @(O.GetFP());
  WriteLn(Ptr = @GetP, ' ', Ptr = @Show);
  Ptr := @(GP());
  WriteLn(Ptr = @GetP, ' ', Ptr = @Show);
  Ptr := @(GP()());
  WriteLn(Ptr = @GetP, ' ', Ptr = @Show);
  O.Free;
end.

(* Output:
GetP
TRUE
Show
GetP
TRUE
GetP
TRUE
GetP
TRUE
GetP
TRUE
GetP
Other
TRUE
GetP
TRUE
GetF
TRUE
Seven
7
GetN
TRUE
GetPX 3
TRUE
TFoo.MGetP
TRUE
Anon
TRUE
Anon
TRUE
GetP
TRUE
GetP
GetP
TRUE
GetGPf
TRUE FALSE
GetPD 1
TRUE
TFoo.GetGP
GetP
FALSE TRUE
TFoo.GetFP
GetP
FALSE TRUE
GetGPf
TRUE FALSE
GetGPf
GetP
FALSE TRUE
*)
