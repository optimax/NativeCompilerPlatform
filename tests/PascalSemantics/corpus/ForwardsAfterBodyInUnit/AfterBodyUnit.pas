unit AfterBodyUnit;

{ Routines of no name in a unit: an interface declaration of a name a variable has, then the implementation's forward
  declarations after their routines' bodies and a body refused; the unit numbers them through its interface and its
  implementation, a number taken between them; an interface declaration repeating one is dropped, taking none. A method's
  nested routine numbered in its own scope. Written for these checks. }

interface

var
  Count: Integer;

procedure Count;
procedure P1;
procedure P1;

implementation

procedure P1;
begin
end;
procedure P1; forward;

procedure P2;
begin
end;
procedure P2;
begin
end;
procedure P2;
  forward;

type
  TC = class
    procedure M;
  end;

procedure TC.M;
  procedure N;
  begin
  end;
  procedure N; forward;
begin
end;

end.
