program ParenthesizedResultAddresses;
{ @(GetP) and Addr((GetP)) of a function whose result is a plain procedural type or a method pointer, its name or its
  call in parentheses, is the code the result holds, as @P of a variable is, as dcc64 37.0 takes it (TO-DO-PAS "Native
  Pascal: @ of a Parenthesized Function of a Procedural Result"): the function called once each time, its result not;
  nil for a nil result; compared with @Show, kept in a Pointer and called back through it; a function of a parameter's
  (@(GetF)); a function of no parameters' (@(GetFF)), not called again; @(GetP()), Addr((GetP)), @((GetP)); a class
  function's named through its class (@(TFoo.CGetP)); a method pointer's (@(GetN) = @TFoo.Click); given to a procedural
  variable (P := @(GetP)). }
type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TFunc1 = function(X: Integer): Integer;
  TNotify = procedure of object;
  TFoo = class
    procedure Click;
    class function CGetP: TProc0;
  end;

var
  Held: TProc0;
  O: TFoo;
  P: TProc0;
  Ptr: Pointer;

procedure Show; begin WriteLn('Show') end;
function Seven: Integer; begin WriteLn('Seven'); Result := 7 end;
function Twice(X: Integer): Integer; begin Result := X * 2 end;
function GetP: TProc0; begin WriteLn('GetP'); Result := Held; end;
function GetF: TFunc1; begin WriteLn('GetF'); Result := Twice; end;
function GetFF: TFunc0; begin WriteLn('GetFF'); Result := Seven; end;
function GetN: TNotify; begin WriteLn('GetN'); Result := O.Click; end;
procedure TFoo.Click; begin WriteLn('Click') end;
class function TFoo.CGetP: TProc0; begin WriteLn('CGetP'); Result := Show; end;

begin
  Held := nil;
  WriteLn(@(GetP) = nil);
  Held := Show;
  WriteLn(@(GetP) = nil);
  WriteLn(@(GetP) = @Show);
  Ptr := @(GetP);
  WriteLn(Ptr = @Show);
  TProc0(Ptr)();
  Ptr := @(GetF);
  WriteLn(Ptr = @Twice, ' ', TFunc1(Ptr)(4));
  Ptr := @(GetFF);
  WriteLn(Ptr = @Seven);
  WriteLn(TFunc0(Ptr)());
  Ptr := @(GetP());
  WriteLn(Ptr = @Show);
  Ptr := Addr((GetP));
  WriteLn(Ptr = @Show);
  WriteLn(@((GetP)) = @Show);
  WriteLn(@(TFoo.CGetP) = @Show);
  O := TFoo.Create;
  WriteLn(@(GetN) = @TFoo.Click);
  O.Free;
  P := @(GetP);
  P;
  WriteLn(@P = @Show);
end.

(* Output:
GetP
TRUE
GetP
FALSE
GetP
TRUE
GetP
TRUE
Show
GetF
TRUE 8
GetFF
TRUE
Seven
7
GetP
TRUE
GetP
TRUE
GetP
TRUE
CGetP
TRUE
GetN
TRUE
GetP
Show
TRUE
*)
