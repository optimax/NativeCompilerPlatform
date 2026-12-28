program ArgumentRangeWarnings;

{ An integer constant beyond the range of its parameter's integer type (TO-DO-PAS "Native Pascal: W1012 for an Integer
  Constant Beyond Every Overload's Range"), as dcc64 37.0 reports it: W1012 for each such argument, of a routine that is
  not overloaded and of overloads none of which holds it, Random's among them, a method's and a procedural value's, a
  subrange's too; nothing where an overload holds it, for a typed constant, which is a variable to the program, nor for
  a typecast's constant, which is of its type. tests\PascalExecution's ConstantArgumentsBeyondRange runs them. }

{$APPTYPE CONSOLE}

type
  TSmall = 1..10;
  TTake = procedure(A: Word);

  TCounter = class
    procedure Add(A: ShortInt); overload;
    procedure Add(A: SmallInt); overload;
  end;

const
  K = 10000000000;
  TC: Int64 = 10000000000;

procedure TCounter.Add(A: ShortInt); begin end;
procedure TCounter.Add(A: SmallInt); begin end;

procedure One(A: Integer); begin end;
procedure Small(A: TSmall); begin end;
procedure Two(A: Byte; B: Integer); begin end;
procedure B(X: Byte); overload; begin end;
procedure B(X: ShortInt); overload; begin end;
procedure G(X: Byte); overload; begin end;
procedure G(X: Int64); overload; begin end;

var
  Take: TTake;
  Counter: TCounter;

begin
  Take := nil;
  Counter := nil;
  WriteLn(Random(10000000000));
  WriteLn(Random(-K));
  One(10000000000);
  One(K div 3);
  One(TC);
  One(Integer(K));
  One(Int64(K));
  Small(20);
  Small(TSmall(20));
  Two(300,
    K);
  B(300);
  B(-200);
  G(300);
  Counter.Add(40000);
  Take(70000);
end.
