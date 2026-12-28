unit OtherUnitTypeNamesUnit;

{ The first unit of OtherUnitTypeNames: its types, named and of no name of their own, which E2010 names after the
  unit's name in the units and the program that use it, and without it in its own code, as dcc64 37.0 names them
  compiling the unit. Without errors, so that dcc64 compiles the program after it (TO-DO-PAS "Native Pascal: F2063 After
  a Used Unit's Errors"): OtherUnitTypeNamesInUnit gives its own code's E2010s. }

interface

type
  TRec = record X: Integer; end;
  TEnum = (ea, eb);
  TSet = set of TEnum;
  TPtr = ^Integer;
  TCls = class end;
  TCR = class of TCls;
  TDyn = array of Integer;
  TSta = array[0..1] of string;
  TSub = 1..5;
  TDist = type Integer;
  TSS = string[10];
  TIntf = interface end;
  TB = record
    F: (bfa, bfb);
    G: record H: Integer; end;
  end;
  TC = class
    F: (cfa, cfb);
  end;
  TBArr = array of record Z: Integer; end;

var
  VRec: TRec;
  VEnum: TEnum;
  VSet: TSet;
  VPtr: TPtr;
  VCls: TCls;
  VCR: TCR;
  VDyn: TDyn;
  VSta: TSta;
  VSub: TSub;
  VDist: TDist;
  VSS: TSS;
  VIntf: TIntf;
  VDA: array of TRec;
  UE: (uea, ueb);
  UR: record X: Integer; end;
  UD: array of (uda, udb);
  UA: array[0..1] of (uaa, uab);
  UB: TB;
  UC: TC;
  UBA: TBArr;

const
  KE: (kea, keb) = kea;

procedure Check;

implementation

var
  J: Integer;

procedure Check;
begin
  J := 1;
end;

end.
