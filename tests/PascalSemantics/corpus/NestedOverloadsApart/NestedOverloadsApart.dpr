program NestedOverloadsApart;

{ A nested routine's overloads and a method's class's join nothing outside them (TO-DO-PAS "Native Pascal: A Nested
  Routine's Overloads Apart From Outer Scopes'"), as dcc64 37.0 finds them: a nested routine's beside the program's, a
  used unit's, an enclosing routine's nested one's and the method's class's member of its name (E2250 for an argument
  only the outer one takes, E2009 'Parameter lists differ' for its procedural value of the outer signature); a class's
  own overloads named bare in its method beside a global routine's, a class helper's too (E2250). Routines of the unit
  level and of the used units still join (UP's). Inner Q, P and UQ are each declared overload alone, which dcc64
  checks as overloads (TO-DO-PAS "Native Pascal: E2250 for a Lone Routine Declared overload"), Baz has two. }

{$APPTYPE CONSOLE}

uses
  NestedOverloadsApartUnit;

type
  TP = procedure(const S: string);

  TFoo = class
    procedure Foo(N: Integer); overload;
    procedure Foo(B: Boolean); overload;
    procedure Baz(N: Integer); overload;
    procedure Work;
  end;

  TFooHelper = class helper for TFoo
    procedure Bar(N: Integer); overload;
    procedure Bar(B: Boolean); overload;
  end;

procedure P(const S: string); overload; begin end;
procedure Foo(const S: string); overload; begin end;
procedure Bar(const S: string); overload; begin end;
procedure UP(N: Integer); overload; begin end;

procedure TFoo.Foo(N: Integer); begin end;
procedure TFoo.Foo(B: Boolean); begin end;
procedure TFoo.Baz(N: Integer); begin end;
procedure TFooHelper.Bar(N: Integer); begin end;
procedure TFooHelper.Bar(B: Boolean); begin end;

procedure TFoo.Work;
  procedure Baz(const S: string); overload; begin end;
  procedure Baz(B: Boolean); overload; begin end;
begin
  Foo(1);
  Foo('a');
  Bar(1);
  Bar('a');
  Baz('a');
  Baz(1);
end;

procedure Outer;
  procedure Q(const S: string); overload; begin end;
  procedure Inner;
    procedure Q(N: Integer); overload; begin end;
    procedure P(N: Integer); overload; begin end;
    procedure UQ(N: Integer); overload; begin end;
  var
    F: TP;
  begin
    Q(1);
    Q('a');
    P(1);
    P('a');
    F := P;
    UQ(1);
    UQ('a');
  end;
begin
  Inner;
end;

begin
  UP(1);
  UP('a');
  Outer;
end.
