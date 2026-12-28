program GenericLocalRoutines;
{ Routines declared in generic code, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: E2570 for a Local Procedure in a
  Generic Method, as dcc64", its probes): a local procedure or function of a generic method, of a generic class's method, a
  constructor and a class function among them, of a generic record's method and of a method of a class declared in a generic
  class is E2570 at its name, on the line of its name where its heading spans two, each one of a method and one nested in
  another; the routine is bound all the same, an error in its body reported after it. An anonymous method there, and local
  types, constants and variables, are taken. A generic routine outside types, Native Pascal's extension (the Language
  Reference's section 13, item 2), keeps its nested routines (tests\PascalExecution's NestedRoutines). }

{$APPTYPE CONSOLE}

type
  TProc0 = reference to procedure;

  TBox<T> = class
  public type
    TInner = class
      procedure Go;
    end;
  public
    constructor Create;
    class function Make: TBox<T>;
    procedure Two;
    procedure Split;
    procedure Inside;
    procedure Anonymous;
    procedure Typed;
  end;

  TRec<T> = record
    procedure Go;
  end;

  TPlain = class
    procedure Go<T>;
  end;

procedure TBox<T>.TInner.Go;

  procedure Line;
  begin
  end;

begin
  Line;
end;

constructor TBox<T>.Create;

  function One: Integer;
  begin
    Result := 1;
  end;

begin
  inherited Create;
  WriteLn(One);
end;

class function TBox<T>.Make: TBox<T>;

  procedure Line;
  begin
  end;

begin
  Line;
  Result := TBox<T>.Create;
end;

procedure TBox<T>.Two;

  procedure First;

    procedure Deep;
    begin
    end;

  begin
    Deep;
  end;

  procedure Second;
  begin
  end;

begin
  First;
  Second;
end;

procedure TBox<T>.Split;

  procedure
    Line;
  begin
  end;

  function
    Count: Integer;
  begin
    Result := 1;
  end;

begin
  Line;
  WriteLn(Count);
end;

procedure TBox<T>.Inside;

  procedure Line;
  begin
    Missing := 1;
  end;

begin
  Line;
end;

procedure TBox<T>.Anonymous;
var
  P: TProc0;
begin
  P := procedure
    begin
      WriteLn('anonymous');
    end;
  P;
end;

procedure TBox<T>.Typed;
type
  TLocal = record
    A: Integer;
  end;
const
  K = 1;
var
  L: TLocal;
begin
  L.A := K;
  WriteLn(L.A);
end;

procedure TRec<T>.Go;

  procedure Line;
  begin
  end;

begin
  Line;
end;

procedure TPlain.Go<T>;

  procedure Line;
  begin
  end;

begin
  Line;
end;

begin
end.
