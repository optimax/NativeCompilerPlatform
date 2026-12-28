program ProceduralAddressPointers;
{ @P of a plain procedural value (neither a method pointer nor a method reference) is the code it holds as a Pointer,
  Delphi's address of its routine, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Procedural Variable's Address
  Against a Pointer"): @P = Ptr, Ptr = @P and @P <> Ptr against a Pointer holding @Show and nil; @P kept in a Pointer,
  compared with @Show and @Other and cast back and called, of a routine whose address the program takes elsewhere and of
  one whose it does not; Addr(P) the same; a variable given TProc0(Ptr), its @ the pointer again and equal to @P of the
  routine's value; a function of a parameter called through its address; @Q := @Other; @@P the variable's address,
  unequal to @P; a record's field; a const parameter; an external routine's (@T = @GetTickCount), a static class
  method's; a variable given a code field's value (HV := RH.Hook) equal to the routine's address and to the field's;
  @P = @Q, @P = @Show and @P = nil of routines' values. }
uses
  Winapi.Windows;

type
  TProc0 = procedure;
  TFunc1 = function(X: Integer): Integer;
  TTick = function: DWORD; stdcall;
  THook = function(X: Integer): Integer; stdcall;
  THolder = record
    P: TProc0;
  end;
  TRecH = record
    Hook: THook;
  end;
  TFoo = class
    class procedure SM; static;
  end;

procedure Show; begin WriteLn('Show') end;
procedure Other; begin WriteLn('Other') end;
procedure Hidden; begin WriteLn('Hidden') end;
function Twice(X: Integer): Integer; begin Result := X * 2 end;
function Thrice(X: Integer): Integer; begin Result := X * 3 end;
function Hooked(X: Integer): Integer; stdcall; begin Result := X + 1 end;
class procedure TFoo.SM; begin WriteLn('SM') end;

procedure TakeP(const P: TProc0; Ptr: Pointer);
begin
  WriteLn(@P = Ptr, ' ', Addr(P) = Ptr);
end;

var
  P, Q: TProc0;
  F: TFunc1;
  T: TTick;
  Ptr, Ptr2: Pointer;
  H: THolder;
  RH: TRecH;
  HV: THook;
begin
  P := nil;
  Ptr := nil;
  WriteLn(@P = Ptr, ' ', Ptr = @P, ' ', @P <> Ptr);
  P := Show;
  Ptr := @Show;
  WriteLn(@P = Ptr, ' ', Ptr = @P, ' ', @P <> Ptr);
  Ptr2 := @P;
  WriteLn(Ptr2 = Ptr, ' ', Ptr2 = @Show, ' ', Ptr2 = @Other);
  TProc0(Ptr2)();
  WriteLn(Addr(P) = @P, ' ', Addr(P) = Ptr, ' ', Addr(P) = @Show, ' ', Addr(P) = nil);
  Ptr2 := Addr(P);
  TProc0(Ptr2)();
  Q := TProc0(Ptr);
  WriteLn(@Q = Ptr, ' ', @Q = @P);
  F := Twice;
  Ptr := @F;
  WriteLn(TFunc1(Ptr)(21));
  WriteLn(@F = @Twice, ' ', @F = Ptr);
  @Q := @Other;
  WriteLn(@Q = @Other);
  Q;
  WriteLn(@@P = @P);
  H.P := Other;
  WriteLn(@H.P = @Other, ' ', @H.P = Ptr);
  TakeP(Show, @Show);
  TakeP(P, @Other);

  P := Hidden;
  Ptr := @P;
  TProc0(Ptr)();
  Q := TProc0(Ptr);
  WriteLn(@Q = @P, ' ', @Q = Ptr);
  Q;
  F := Thrice;
  Ptr := Addr(F);
  WriteLn(TFunc1(Ptr)(5));
  T := GetTickCount;
  WriteLn(@T = @GetTickCount, ' ', @T <> nil);
  P := TFoo.SM;
  WriteLn(@P = @TFoo.SM);
  Ptr := @P;
  TProc0(Ptr)();
  RH.Hook := Hooked;
  HV := RH.Hook;
  WriteLn(@HV = @Hooked, ' ', @HV = @RH.Hook, ' ', HV(1), ' ', @RH.Hook = @HV);
  P := Show;
  Q := P;
  WriteLn(@P = @Q, ' ', @P <> @Q, ' ', @P = @Show, ' ', @Show = @P, ' ', @P = nil);
end.

(* Output:
TRUE TRUE FALSE
TRUE TRUE FALSE
TRUE TRUE FALSE
Show
TRUE TRUE TRUE FALSE
Show
TRUE TRUE
42
TRUE TRUE
TRUE
Other
FALSE
TRUE FALSE
TRUE TRUE
FALSE FALSE
Hidden
TRUE TRUE
Hidden
15
TRUE TRUE
TRUE
SM
TRUE TRUE 2 TRUE
TRUE FALSE TRUE TRUE FALSE
*)
