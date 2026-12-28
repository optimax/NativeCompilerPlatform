program PropertyFieldTypes;

{$APPTYPE CONSOLE}

// A property's field, reader and writer of another type than the property's, as dcc64 37.0 reports them (TO-DO-PAS
// "Native Pascal: A TArray<Integer> Property Reading an array of Integer Field, and a ShortString Property Reading a
// string[20] Field, as dcc64"): a dynamic array dcc64 takes as the property's TArray<X> or TMy<X> (an array of X, an array
// of NativeInt for a TArray<Int64>, an array of TInts for a TArray<TInts>; a reader's result and a writer's value of a
// TMy<Integer> too) is the property's; a field of a type dcc64 names as the property's is E2008 (string[20] or
// string[255] of a ShortString property), of any other type E2010 naming both (a TS20 of a ShortString, an array of
// Integer of a TInts, an array of array of Integer of a TArray<TInts>, a static array). dcc64's lines. Written for these
// checks.

type
  TS20 = string[20];
  TS255 = string[255];
  TInts = array of Integer;
  TInts2 = array of Integer;
  TMy<T> = array of T;
  TC1 = class
    F: string[20];
    property P: ShortString read F;
  end;
  TC2 = class
    F: string[20];
    property P: string read F;
  end;
  TC3 = class
    F: string[20];
    property P: TS20 read F;
  end;
  TC4 = class
    F: TS20;
    property P: ShortString read F;
  end;
  TC5 = class
    F: string[255];
    property P: ShortString read F;
  end;
  TC6 = class
    F: TS255;
    property P: ShortString read F;
  end;
  TC7 = class
    F: ShortString;
    property P: TS20 read F;
  end;
  TC8 = class
    F: string[20];
    property P: ShortString read F write F;
  end;
  TC9 = class
    F: string[30];
    property P: TS20 read F;
  end;
  TD1 = class
    F: array of Integer;
    property P: TInts read F write F;
  end;
  TD2 = class
    F: TInts;
    property P: TArray<Integer> read F;
  end;
  TD3 = class
    F: TInts;
    property P: TInts2 read F;
  end;
  TD4 = class
    F: array of Byte;
    property P: TArray<Integer> read F;
  end;
  TD5 = class
    F: TArray<Integer>;
    property P: TInts read F;
  end;
  TD6 = class
    F: array of string;
    property P: TArray<string> read F;
  end;
  TD7 = class
    F: array of array of Integer;
    property P: TArray<TArray<Integer>> read F;
  end;
  TD8 = class
    F: array[0..2] of Integer;
    property P: TArray<Integer> read F;
  end;
  TE1 = class
    F: TMy<Integer>;
    property P: TArray<Integer> read F;
  end;
  TE2 = class
    F: array of Integer;
    property P: TMy<Integer> read F;
  end;
  TE3 = class
    F: TArray<NativeInt>;
    property P: TArray<Int64> read F;
  end;
  TE4 = class
    F: array of NativeInt;
    property P: TArray<Int64> read F;
  end;
  TE5 = class
    function GetP: TMy<Integer>;
    property P: TArray<Integer> read GetP;
  end;
  TE6 = class
    procedure SetP(const V: TMy<Integer>);
    property P: TArray<Integer> write SetP;
  end;
  TE7 = class
    F: array of TInts;
    property P: TArray<TInts> read F;
  end;
  TE8 = class
    F: array of array of Integer;
    property P: TArray<TInts> read F;
  end;
  TE9 = class
    F: TArray<TArray<Integer>>;
    property P: TArray<TMy<Integer>> read F;
  end;
  TR = record
    F: array of Integer;
    property P: TArray<Integer> read F write F;
  end;

function TE5.GetP: TMy<Integer>;
begin
  Result := nil;
end;

procedure TE6.SetP(const V: TMy<Integer>);
begin
end;

begin
end.
