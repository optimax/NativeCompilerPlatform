program NativeIntInstanceNames;

{$APPTYPE CONSOLE}

{ A generic type's instance of NativeInt, NativeUInt or PChar named in E2010 and E2014 by the types they are on Win64, as
  dcc64 37.0 names it (TO-DO-PAS "Native Pascal: E2010 Naming a TArray<NativeInt> as dcc64's TArray<Int64>"), each error on
  dcc64's line: TArray<NativeInt> 'TArray<Int64>', TArray<NativeUInt> 'TArray<UInt64>', TArray<IntPtr> 'TArray<Int64>',
  nested ones, a generic dynamic array type's, a generic class's, record's and System.Generics.Collections' list's (npas
  keeps TBox<NativeInt> an instance of its own, but names it as dcc64 does), TArray<PChar> 'TArray<PWideChar>', two type
  arguments 'TDictionary<string,Int64>', a nested type of an instance 'TG<Int64>.TGN'; a type declared type NativeInt and
  PNativeInt keep their names. }

uses
  System.Generics.Collections;

type
  TMy<T> = array of T;
  TBox<T> = class
    V: T;
  end;
  TRec<T> = record
    V: T;
  end;
  TG<T> = class
  type
    TGN = record
      V: T;
    end;
  end;
  TPair2<K, V> = record
    A: K;
    B: V;
  end;
  TIA = array of Int64;
  TN = type NativeInt;

var
  TIAV: TIA;
  DN: TArray<NativeInt>;
  DNU: TArray<NativeUInt>;
  DP: TArray<IntPtr>;
  TTN: TArray<TArray<NativeInt>>;
  MN: TMy<NativeInt>;
  BN: TBox<NativeInt>;
  RN: TRec<NativeInt>;
  LN: TList<NativeInt>;
  DTN: TArray<TN>;
  DBN: TArray<TBox<NativeInt>>;
  DPN: TArray<PNativeInt>;
  DI: TArray<Integer>;
  DPC: TArray<PChar>;
  DD: TDictionary<string, NativeInt>;
  PP: TPair2<NativeUInt, NativeInt>;
  GN: TG<NativeInt>.TGN;
  DS: TArray<TPair2<PChar, IntPtr>>;
  S: string;
  I: Integer;

begin
  TIAV := DN;
  TIAV := DNU;
  TIAV := DP;
  TIAV := TTN;
  TIAV := MN;
  I := BN;
  I := RN;
  I := LN;
  TIAV := DTN;
  TIAV := DBN;
  TIAV := DPN;
  S := DN;
  DN := S;
  DI := DN;
  DN := DI;
  I := DPC;
  I := DD;
  I := PP;
  I := GN;
  I := DS;
  DPC;
  PP;
end.
