using SonyPodsWin.Protocol;
void Check(bool ok){if(!ok)throw new Exception();}
Check(Convert.ToHexString(Table1.SetBgm(true,2))=="0EE8090002");
Check(Convert.ToHexString(Table1.SetBgm(false,1))=="0EE8090101");
Check(Convert.ToHexString(Table1.BuildSetCinemaMode(true))=="0EE80400");
Check(Convert.ToHexString(Table1.BuildSetCinemaMode(false))=="0EE80401");
Check(Table1.Parse([14,231,9,0,2]) is ListeningReply{Active:true,Room:2,Status:false});
Check(Table1.Parse([14,233,4,1]) is ListeningReply{Active:false,Status:false});
Check(Table1.Parse([14,229,9,1,2,6,0]) is ListeningReply{Active:false,Status:true});
Check(Table1.Parse([14,227,4,0]) is ListeningReply{Active:true,Status:true});
Check(Table1.Parse([14,227,4]) is not ListeningReply);
var bytes = Enumerable.Range(0,256).Select(i=>(byte)i).ToArray();
Check(SonyTandemFraming.Unescape(SonyTandemFraming.Escape(bytes)).SequenceEqual(bytes));
Console.WriteLine("10 protocol checks passed");
