program GenericSizeOfIncomplete;

{ SizeOf of a generic type's instance in a type section, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: The
  Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64"): E2086 naming the
  generic type with its type parameters where no declaration of the unit before the section named the instance (a class's
  or a record's constant, an array type's bound, a method's parameter's default, another unit's instance, one named
  earlier in the same section, twice in one expression, each SizeOf), and of an instance at a generic type's own type
  parameter in its declaration; none where a variable, a constant, a typed constant, a routine's parameter or a type of an
  earlier section named it, nor outside a type section. }

{$APPTYPE CONSOLE}

uses
  System.Generics.Collections;

type
  TDuo<T> = record A, B: T; end;
  TG1<T> = record A: T; end;
  TG2<T> = record A: T; end;
  TG3<T> = record A: T; end;
  TG4<T> = record A: T; end;
  TG5<T> = record A: T; end;
  TG6<T> = class A: T; end;
  TG7<T> = record A: T; end;
  TG8<T> = record A: T; end;
  TG9<T> = record A: T; end;
  TG10<T> = record A: T; end;
  TAlias1 = TG1<Integer>;
  TBox<T> = class
    const KD = SizeOf(TDuo<T>);
    const KA = SizeOf(TArray<T>);
  end;

var
  V2: TG2<Integer>;

const
  K3 = SizeOf(TG3<Integer>);
  C4: TG4<Integer> = (A: 1);
  KTop = SizeOf(TG10<Byte>);

procedure UseG5(X: TG5<Integer>);
begin
end;

type
  THolder = class
    const K = SizeOf(TDuo<Integer>);
  end;
  TRecK = record
    const K = SizeOf(TPair<Integer, Integer>);
  end;
  TArr = array[0..SizeOf(TArray<Byte>)] of Byte;
  TMeth = class
    procedure P(X: Integer = SizeOf(TG6<Byte>));
  end;
  TX1 = class const K = SizeOf(TG1<Integer>); end;
  TX2 = class const K = SizeOf(TG2<Integer>); end;
  TX3 = class const K = SizeOf(TG3<Integer>); end;
  TX4 = class const K = SizeOf(TG4<Integer>); end;
  TX5 = class const K = SizeOf(TG5<Integer>); end;
  TAlias7 = TG7<Integer>;
  TX7 = class const K = SizeOf(TG7<Integer>); end;
  TX8 = class const K = SizeOf(TG8<Byte>) + SizeOf(TG8<Byte>); end;
  TX9a = class const K = SizeOf(TG9<Integer>); end;
  TX9b = class const K = SizeOf(TG9<Integer>); end;

procedure TMeth.P(X: Integer);
begin
end;

begin
  Writeln(V2.A, ' ', K3, ' ', C4.A, ' ', KTop, ' ', SizeOf(TDuo<Word>));
end.
