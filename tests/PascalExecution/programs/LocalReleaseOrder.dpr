program LocalReleaseOrder;

{ A routine's locals released at its end as dcc64 37.0 releases them (TO-DO-PAS "Native Pascal: A Local Record's Counted
  Fields Released From the Last"): its managed records first, in the reverse of their order, then its other locals whose
  release runs code (an interface, a record or a static array holding one), in the reverse of their order, each as a
  whole: a record's fields from the last, a static array's elements from the first. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TTracked = record
    Tag: Integer;
    class operator Initialize(out R: TTracked);
    class operator Finalize(var R: TTracked);
  end;

  TNoisy = class(TInterfacedObject)
    Tag: Integer;
    constructor Create(ATag: Integer);
    destructor Destroy; override;
  end;

  TPlain = record
    I1: IInterface;
    S: string;
    I2: IInterface;
  end;

  TNested = record
    A: TPlain;
    I3: IInterface;
  end;

class operator TTracked.Initialize(out R: TTracked);
begin
  R.Tag := 0;
end;

class operator TTracked.Finalize(var R: TTracked);
begin
  WriteLn('fin ', R.Tag);
end;

constructor TNoisy.Create(ATag: Integer);
begin
  inherited Create;
  Tag := ATag;
end;

destructor TNoisy.Destroy;
begin
  WriteLn('destroy ', Tag);
  inherited;
end;

procedure Order1;
var
  P: TPlain;
  T: TTracked;
begin
  P.I1 := TNoisy.Create(1);
  P.I2 := TNoisy.Create(2);
  T.Tag := 3;
  WriteLn('order1 end');
end;

procedure Order2;
var
  T: TTracked;
  P: TPlain;
begin
  T.Tag := 4;
  P.I1 := TNoisy.Create(5);
  P.I2 := TNoisy.Create(6);
  WriteLn('order2 end');
end;

procedure Simple;
var
  I1: IInterface;
  P: TPlain;
  I2: IInterface;
  A: array[0..1] of IInterface;
  I3: IInterface;
begin
  I1 := TNoisy.Create(11);
  P.I1 := TNoisy.Create(12);
  P.I2 := TNoisy.Create(13);
  I2 := TNoisy.Create(14);
  A[0] := TNoisy.Create(15);
  A[1] := TNoisy.Create(16);
  I3 := TNoisy.Create(17);
  WriteLn('simple end');
end;

procedure Nested;
var
  N: TNested;
  PA: array[0..1] of TPlain;
begin
  N.A.I1 := TNoisy.Create(21);
  N.A.I2 := TNoisy.Create(22);
  N.I3 := TNoisy.Create(23);
  PA[0].I1 := TNoisy.Create(24);
  PA[0].I2 := TNoisy.Create(25);
  PA[1].I1 := TNoisy.Create(26);
  WriteLn('nested end');
end;

procedure Raised;
var
  I1, I2: IInterface;
begin
  I1 := TNoisy.Create(31);
  I2 := TNoisy.Create(32);
  raise Exception.Create('raised');
end;

procedure Captured;
var
  I1: IInterface;
  P: TProc;
begin
  I1 := TNoisy.Create(41);
  P := procedure
    begin
      WriteLn('captured ', I1 <> nil);
    end;
  P();
  WriteLn('captured end');
end;

begin
  Order1;
  Order2;
  Simple;
  Nested;
  try
    Raised;
  except
    on E: Exception do
      WriteLn('caught ', E.Message);
  end;
  Captured;
  WriteLn('done');
end.

(* Output:
order1 end
fin 3
destroy 2
destroy 1
order2 end
fin 4
destroy 6
destroy 5
simple end
destroy 17
destroy 15
destroy 16
destroy 14
destroy 13
destroy 12
destroy 11
nested end
destroy 25
destroy 24
destroy 26
destroy 23
destroy 22
destroy 21
destroy 32
destroy 31
caught raised
captured TRUE
captured end
destroy 41
done
*)
