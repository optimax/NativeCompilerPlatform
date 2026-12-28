unit ConventionUnit;

{ Declarations of one key that differ in their calling convention in a unit: in the interface, E2037 where the
  convention is read, then E2004 at the token after the declaration, the later one dropped; an implementation of
  another convention than the interface's E2037, one that names none taking the interface's; a forward declaration in
  the implementation repeating an interface one waits with it (E2037 for its convention, E2065 at its forward directive
  where no implementation comes). Written for these checks. }

interface

procedure P1;
procedure P1; stdcall;
procedure P2(X: Integer); overload;
procedure P2(X: Integer); overload; cdecl;
procedure P3; stdcall;
procedure P3;
procedure P4; stdcall;
procedure P4; register;
procedure P5(X: Integer);
procedure P5(X: Integer); stdcall; var V1: Integer;
procedure Q1;
procedure Q2; stdcall;
procedure Q3; cdecl;
procedure Q4;
procedure Q5;

implementation

procedure Q1; stdcall;
begin
end;

procedure Q2;
begin
end;

procedure Q3; stdcall;
begin
end;

procedure Q4; stdcall; forward;

procedure Q4;
begin
end;

procedure Q5; forward;

procedure P2(X: Integer);
begin
end;

procedure P3;
begin
end;

procedure P5(X: Integer);
begin
end;

end.
