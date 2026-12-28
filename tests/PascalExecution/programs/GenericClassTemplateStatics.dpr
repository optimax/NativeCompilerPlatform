program GenericClassTemplateStatics;
{ A generic class's class variables, class constructor and class destructor (TO-DO-PAS "Native Pascal: Generic Classes as
  Templates, Step 2: Class Variables and Class Constructors"): each instance's class variables its own (a count, the last
  value of the type parameter, a string), read and written in its methods, its class methods, a static class method and
  a class property, and on the class's instances in other code; each instance's class constructor run by the first unit
  that names it, in the order of initialization, its class destructor in the reverse order with its class variables ended
  after it; an instance at an interface and at a record beside those at plain types; a class with a class variable and no
  class constructor; a class holding both at its type parameter. dcc64 37.0's output, at -O0 and -O2. Written for these
  checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericClassStaticsA,
  GenericClassStaticsB;

type
  TRec = record
    A: Integer;
    B: Double;
  end;

var
  C: TCounter<Integer>;
  D: TCounter<Double>;
  I: TCounter<IInterface>;
  R: TCounter<TRec>;
  V: TRec;
begin
  try
    WriteLn('main');
    UnitUses;
    UnitBUses;
    C := TCounter<Integer>.Create(5);
    C.Bump;
    TCounter<Integer>.Hit(6);
    WriteLn(TCounter<Integer>.Count, ' ', TCounter<Integer>.Last, ' ', TCounter<Integer>.Named, ' ', C.Item);
    D := TCounter<Double>.Create(2.5);
    D.Bump;
    WriteLn(TCounter<Double>.Count, ' ', TCounter<Double>.Last:0:2, ' ', TCounter<Double>.Named);
    TCounter<Double>.Total := 3;
    WriteLn(TCounter<Double>.Total, ' ', TCounter<Integer>.Total, ' ', TCounter<Byte>.Total, ' ', TCounter<Word>.Total);
    I := TCounter<IInterface>.Create(nil);
    I.Bump;
    WriteLn(TCounter<IInterface>.Count, ' ', TCounter<IInterface>.Last = nil, ' ', TCounter<IInterface>.Named);
    V.A := 4;
    V.B := 1.5;
    R := TCounter<TRec>.Create(V);
    R.Bump;
    WriteLn(TCounter<TRec>.Count, ' ', TCounter<TRec>.Last.A, ' ', TCounter<TRec>.Named);
    WriteLn(THolder<Integer>.Plain, ' ', THolder<Integer>.Plain, ' ', THolder<Byte>.Plain, ' ', THolder<Double>.Counted(0.5), ' ',
      TCounter<Double>.Count);
    WriteLn(TPlain<Integer>.Used, ' ', TPlain<Word>.Used, ' ', TPlain<string>.Used);
    C.Free;
    D.Free;
    I.Free;
    R.Free;
  except
    on E: Exception do WriteLn('main: ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('done');
end.

(* Output:
start TCounter<System.Byte> 0
start TCounter<System.string> 0
A initialization
start TCounter<System.Word> 0
start TCounter<System.Integer> 0
B initialization
start TCounter<System.Double> 0
start TCounter<System.IInterface> 0
start TCounter<GenericClassTemplateStatics.TRec> 0
main
unit A 1 1 unit n23/1
unit B 1 1 2 9
112 6 n24/112 5
110 2.50 n23/110
3 112 1 1
110 TRUE n27/110
110 4 n42/110
2 4 2 4 4
4 2 0
done
end TCounter<GenericClassTemplateStatics.TRec> 110 n42
end TCounter<System.IInterface> 110 n27
end TCounter<System.Double> 4 n23
B finalization
end TCounter<System.Integer> 112 n24
end TCounter<System.Word> 1 n21
A finalization
end TCounter<System.string> 1 n23
end TCounter<System.Byte> 1 n21
*)
