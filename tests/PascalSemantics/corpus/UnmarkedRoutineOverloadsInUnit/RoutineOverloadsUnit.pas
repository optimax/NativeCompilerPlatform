unit RoutineOverloadsUnit;

{ Routines of one name not all declared overload: in the interface (E2267, E2254, E2004 and E2065 for one never
  implemented), and in the implementation beside the interface's (E2267, E2254, their routines declared all the same and
  called), then the interface's routines implemented. Written for these checks. }

interface

procedure P1(X: Integer);
procedure P1(X: string);
procedure P2(X: Integer); overload;
procedure P2(X: string);
procedure P3(X: Integer);
procedure P3(X: Integer); overload;
procedure P4(X: Integer);
procedure P5(X: Integer); overload;

implementation

procedure P4(X: string); overload; begin end;
procedure P5(X: string); overload; begin end;

procedure Use;
begin
  P4('a');
  P5('a');
end;

procedure P1(X: Integer); begin end;
procedure P1(X: string); begin end;
procedure P2(X: Integer); begin end;
procedure P3(X: Integer); begin end;
procedure P4(X: Integer); begin end;
procedure P5(X: Integer); begin end;

end.
