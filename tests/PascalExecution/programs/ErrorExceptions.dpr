program ErrorExceptions;
{ System's Error in a program that uses SysUtils (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as dcc64
  37.0's program runs it: each TRuntimeError's kind raised as its exception, with its message; a value beyond the kinds
  as the kind of its low 7 bits (129 reOutOfMemory's), and reNone and the values whose bits are beyond the kinds as the
  EInOutError of InOutRes, which it clears; the classes SysUtils adds for it and their ancestors. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

var
  I: Integer;
  T: Text;

procedure Attempt(Value: Integer);
begin
  try
    Error(TRuntimeError(Value));
    WriteLn(Value, ' not raised');
  except
    on E: EInOutError do
      WriteLn(Value, ' ', E.ClassName, ' ', E.ErrorCode, ' ', E.Message);
    on E: Exception do
      WriteLn(Value, ' ', E.ClassName, ' ', E.Message);
  end;
end;

begin
  for I := 0 to Ord(High(TRuntimeError)) do
    Attempt(I);
  Attempt(29);
  Attempt(129);
  Attempt(200);
  {$I-}
  AssignFile(T, ParamStr(0) + '.missing');
  Reset(T);
  {$I+}
  Attempt(0);
  WriteLn('IOResult ', IOResult);
  WriteLn(EPrivilege.ClassParent.ClassName, ' ', EControlC.ClassParent.ClassName, ' ', EExternalException.ClassParent.ClassName,
    ' ', ENoMonitorSupportException.ClassParent.ClassName, ' ', EObjectDisposed.ClassParent.ClassName);
end.

(* Output:
0 EInOutError 0 I/O error 0
1 EOutOfMemory Out of memory
2 EInvalidPointer Invalid pointer operation
3 EDivByZero Division by zero
4 ERangeError Range check error
5 EIntOverflow Integer overflow
6 EInvalidOp Invalid floating point operation
7 EZeroDivide Floating point division by zero
8 EOverflow Floating point overflow
9 EUnderflow Floating point underflow
10 EInvalidCast Invalid class typecast
11 EAccessViolation Access violation
12 EPrivilege Privileged instruction
13 EControlC Control-C hit
14 EStackOverflow Stack overflow
15 EVariantError Invalid variant type conversion
16 EVariantError Invalid variant operation
17 EVariantError Variant method calls not supported
18 EVariantError Error creating variant or safe array
19 EVariantError Invalid argument
20 EVariantError Variant or safe array index out of bounds
21 EAssertionFailed Assertion failed
22 EExternalException External exception %x
23 EIntfCastError Interface not supported
24 ESafecallException Exception in safecall method
25 EMonitorLockException Object lock not owned
26 ENoMonitorSupportException Monitor support function not initialized
27 ENotImplemented Feature not implemented
28 EObjectDisposed Method called on disposed object
29 EInOutError 0 I/O error 0
129 EOutOfMemory Out of memory
200 EInOutError 0 I/O error 0
0 EInOutError 2 File not found
IOResult 0
EExternal EExternal EExternal EMonitor Exception
*)
