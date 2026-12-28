program ProceduralAddressErrors;

{ Addresses of procedural values, as dcc64 37.0 takes them: @R of a reference to type's variable is its address (TO-DO-PAS
  "Native Pascal: @ of a Reference-to Variable as Its Address"), a pointer, which a reference does not take (R2 := @R
  E2010), and no variable (@R := Ptr E2064, as @I := Ptr), a function's reference in parentheses no variable (@(GetR),
  Addr((GetR)) E2036). A function's result of a plain procedural type or a method pointer in parentheses, its name or its
  call, is the code it holds (TO-DO-PAS "Native Pascal: @ of a Parenthesized Function of a Procedural Result": @(GetP),
  @(GetP()), Addr((GetFF)), @(GetN), @(TFoo.CGetP), P := @(GetP)), but a method's named through an object (@(O.GetP),
  @(O.CGetP) E2036). The legal cases beside them. }

{$APPTYPE CONSOLE}

type
  TRef0 = reference to procedure;
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TNotify = procedure of object;
  TFoo = class
    function GetP: TProc0;
    class function CGetP: TProc0;
  end;

function GetR: TRef0; begin Result := nil; end;
function GetP: TProc0; begin Result := nil; end;
function GetFF: TFunc0; begin Result := nil; end;
function GetN: TNotify; begin Result := nil; end;
function TFoo.GetP: TProc0; begin Result := nil; end;
class function TFoo.CGetP: TProc0; begin Result := nil; end;

var
  R, R2: TRef0;
  P: TProc0;
  Ptr: Pointer;
  I: Integer;
  B: Boolean;
  O: TFoo;

begin
  R2 := @R;
  @R := Ptr;
  @I := Ptr;
  Ptr := @(GetR);
  Ptr := Addr((GetR));
  Ptr := @(O.GetP);
  Ptr := @(O.CGetP);
  Ptr := @R;
  Ptr := Addr(R);
  B := @R = @R2;
  B := @R <> nil;
  B := PPointer(@R)^ = PPointer(@R2)^;
  @P := Ptr;
  Ptr := @(GetP);
  Ptr := @(GetP());
  Ptr := Addr((GetFF));
  Ptr := @(GetN);
  Ptr := @(TFoo.CGetP);
  P := @(GetP);
  B := @(GetP) = @P;
end.
