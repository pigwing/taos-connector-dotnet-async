using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TDengine.Driver;
using TDengine.Driver.Client;
using TDengine.Driver.Client.Websocket;
using TDengine.Driver.Impl.WebSocketMethods.Protocol;
using Test.Fixture;
using Xunit;
using Xunit.Abstractions;

namespace Driver.Test.Client.Query
{
    public partial class ClientAsync
    {
        private readonly ITestOutputHelper _output;
        private readonly string _createTableSql;
        private readonly string _nativeConnectString;
        private readonly string _wsConnectString;

        public ClientAsync(ITestOutputHelper output)
        {
            this._output = output;
            this._createTableSql = "create table if not exists all_type(ts timestamp," +
                                   "c1 bool," +
                                   "c2 tinyint," +
                                   "c3 smallint," +
                                   "c4 int," +
                                   "c5 bigint," +
                                   "c6 tinyint unsigned," +
                                   "c7 smallint unsigned," +
                                   "c8 int unsigned," +
                                   "c9 bigint unsigned," +
                                   "c10 float," +
                                   "c11 double," +
                                   "c12 binary(20)," +
                                   "c13 nchar(20)," +
                                   "c14 varbinary(20)," +
                                   "c15 geometry(100)" +
                                   ")" +
                                   "tags(t json)";
            this._nativeConnectString = TestConnectionOptions.NativeConnectionString();
            this._wsConnectString = TestConnectionOptions.WebSocketConnectionString();
        }

        private object?[][] GenerateValue(TDenginePrecision precision, out string sql)
        {
            Random rand = new Random();
            bool v1 = true;
            sbyte v2 = (sbyte)rand.Next(sbyte.MinValue, sbyte.MaxValue);
            short v3 = (short)rand.Next(short.MinValue, short.MaxValue);
            int v4 = rand.Next();
            long v5 = rand.Next();
            byte v6 = (byte)rand.Next(byte.MinValue, byte.MaxValue);
            ushort v7 = (ushort)rand.Next(ushort.MinValue, ushort.MaxValue);
            uint v8 = (uint)rand.Next();
            ulong v9 = (ulong)rand.Next();
            float v10 = (float)rand.NextDouble();
            double v11 = rand.NextDouble();
            var dateTime = DateTime.Now;
            long ts = 0;
            long nextSecond = 0;
            switch (precision)
            {
                case TDenginePrecision.TSDB_TIME_PRECISION_MILLI:
                    ts = (dateTime.ToUniversalTime().Ticks - TDengineConstant.TimeZero.Ticks) / 10000;
                    nextSecond = (dateTime.Add(TimeSpan.FromSeconds(1)).ToUniversalTime().Ticks -
                                  TDengineConstant.TimeZero.Ticks) / 10000;
                    break;
                case TDenginePrecision.TSDB_TIME_PRECISION_NANO:
                    ts = (dateTime.ToUniversalTime().Ticks - TDengineConstant.TimeZero.Ticks) * 100;
                    nextSecond = (dateTime.Add(TimeSpan.FromSeconds(1)).ToUniversalTime().Ticks -
                                  TDengineConstant.TimeZero.Ticks) * 100;
                    break;
                case TDenginePrecision.TSDB_TIME_PRECISION_MICRO:
                    ts = (dateTime.ToUniversalTime().Ticks - TDengineConstant.TimeZero.Ticks) / 10;
                    nextSecond = (dateTime.Add(TimeSpan.FromSeconds(1)).ToUniversalTime().Ticks -
                                  TDengineConstant.TimeZero.Ticks) / 10;
                    break;
            }

            sql = string.Format(
                "values({0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},'test_binary','test_nchar','test_varbinary','POINT(100 100)')({12},null,null,null,null,null,null,null,null,null,null,null,null,null,null,null)",
                ts,
                v1, v2, v3, v4, v5, v6, v7, v8, v9, v10, v11,
                nextSecond);
            return new object?[][]
            {
                new object[]
                {
                    TDengineConstant.ConvertTimeToDatetime(ts, precision), v1, v2, v3, v4, v5, v6, v7, v8, v9, v10, v11,
                    Encoding.UTF8.GetBytes("test_binary"),
                    "test_nchar", Encoding.UTF8.GetBytes("test_varbinary"),
                    new byte[]
                    {
                        0x01, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x59, 0x40, 0x00, 0x00,
                        0x00, 0x00, 0x00, 0x00, 0x59, 0x40
                    }
                },
                new object?[]
                {
                    TDengineConstant.ConvertTimeToDatetime(nextSecond, precision), null, null, null, null, null, null,
                    null, null, null, null, null, null, null, null, null
                }
            };
        }

        private static Array[] TransposeToTypedArrays(object?[][] data)
        {
            var aTs = new DateTime[] { (DateTime)data[0][0]!, (DateTime)data[1][0]! };
            var a1 = new bool?[] { (bool)data[0][1]!, (bool?)data[1][1], };
            var a2 = new sbyte?[] { (sbyte)data[0][2]!, (sbyte?)data[1][2] };
            var a3 = new short?[] { (short)data[0][3]!, (short?)data[1][3] };
            var a4 = new int?[] { (int)data[0][4]!, (int?)data[1][4] };
            var a5 = new long?[] { (long)data[0][5]!, (long?)data[1][5] };
            var a6 = new byte?[] { (byte)data[0][6]!, (byte?)data[1][6] };
            var a7 = new ushort?[] { (ushort)data[0][7]!, (ushort?)data[1][7] };
            var a8 = new uint?[] { (uint)data[0][8]!, (uint?)data[1][8] };
            var a9 = new ulong?[] { (ulong)data[0][9]!, (ulong?)data[1][9] };
            var a10 = new float?[] { (float)data[0][10]!, (float?)data[1][10] };
            var a11 = new double?[] { (double)data[0][11]!, (double?)data[1][11] };
            var aBinary = new byte[]?[] { (byte[]?)data[0][12]!, (byte[]?)data[1][12] };
            var aNchar = new string?[] { (string?)data[0][13]!, (string?)data[1][13] };
            var aVarBinary = new byte[]?[] { (byte[]?)data[0][14]!, (byte[]?)data[1][14] };
            var aGeometry = new byte[]?[] { (byte[]?)data[0][15]!, (byte[]?)data[1][15] };
            return new Array[]
                { aTs, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, aBinary, aNchar, aVarBinary, aGeometry };
        }

        private string PrecisionString(TDenginePrecision precision)
        {
            switch (precision)
            {
                case TDenginePrecision.TSDB_TIME_PRECISION_NANO:
                    return "ns";
                case TDenginePrecision.TSDB_TIME_PRECISION_MICRO:
                    return "us";
                case TDenginePrecision.TSDB_TIME_PRECISION_MILLI:
                    return "ms";
            }

            return "ms";
        }

        private async Task QueryAsyncTest(string connectString, string db, TDenginePrecision precision)
        {
            var data = this.GenerateValue(precision, out var insertSql);

            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision '{PrecisionString(precision)}'");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync(this._createTableSql);
                    string insertQuery = string.Format("insert into t1 using all_type tags('{{\"a\":\"b\"}}') {0}",
                        insertSql);
                    await client.ExecAsync(insertQuery);
                    string query = "select * from all_type order by ts asc";
                    using (var rows = await client.QueryAsync(query))
                    {
                        this.AssertColumn(rows);
                        await this.AssertValue(rows, data);
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }

        private async Task QueryWithReqIDAsyncTest(string connectString, string db, TDenginePrecision precision)
        {
            var data = this.GenerateValue(precision, out var insertSql);

            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}", ReqId.GetReqId());
                    await client.ExecAsync($"create database {db} precision '{PrecisionString(precision)}'", ReqId.GetReqId());
                    await client.ExecAsync($"use {db}", ReqId.GetReqId());
                    await client.ExecAsync(this._createTableSql, ReqId.GetReqId());
                    string insertQuery = string.Format("insert into t1 using all_type tags('{{\"a\":\"b\"}}') {0}",
                        insertSql);
                    await client.ExecAsync(insertQuery, ReqId.GetReqId());
                    string query = "select * from all_type order by ts asc";
                    using (var rows = await client.QueryAsync(query, ReqId.GetReqId()))
                    {
                        this.AssertColumn(rows);
                        await this.AssertValue(rows, data);
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }


        private async Task StmtAsyncTest(string connectString, string db, TDenginePrecision precision)
        {
            var data = this.GenerateValue(precision, out _);

            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision '{PrecisionString(precision)}'");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync(this._createTableSql);
                    var stmt = await client.StmtInitAsync();
                    StringBuilder questionMarks = new StringBuilder();
                    var count = data[0].Length;
                    for (int i = 0; i < count; i++)
                    {
                        questionMarks.Append("?");
                        if (i < count - 1)
                        {
                            questionMarks.Append(", ");
                        }
                    }

                    var values = questionMarks.ToString();
                    await stmt.PrepareAsync($"insert into ? using all_type tags(?) values({values})");
                    var isInsert = stmt.IsInsert();
                    Assert.True(isInsert);
                    await stmt.SetTableNameAsync("t1");
                    await stmt.SetTagsAsync(new object[] { "{\"a\":\"b\"}" });
                    await stmt.BindRowAsync(data[0]);
                    await stmt.BindRowAsync(data[1]);
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    var affected = stmt.Affected();
                    Assert.Equal((long)2, affected);
                    await stmt.PrepareAsync("select * from all_type where ts >= ? order by ts asc");
                    isInsert = stmt.IsInsert();
                    Assert.False(isInsert);
                    await stmt.BindRowAsync(new object[] { data[0][0]! });
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    using (var rows = await stmt.ResultAsync())
                    {
                        this.AssertColumn(rows);
                        await this.AssertValue(rows, data);
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }


        private async Task StmtWithReqIDAsyncTest(string connectString, string db, TDenginePrecision precision)
        {
            var data = this.GenerateValue(precision, out _);

            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}", ReqId.GetReqId());
                    await client.ExecAsync($"create database {db} precision '{PrecisionString(precision)}'", ReqId.GetReqId());
                    await client.ExecAsync($"use {db}", ReqId.GetReqId());
                    await client.ExecAsync(this._createTableSql, ReqId.GetReqId());
                    var stmt = await client.StmtInitAsync(ReqId.GetReqId());
                    StringBuilder questionMarks = new StringBuilder();
                    var count = data[0].Length;
                    for (int i = 0; i < count; i++)
                    {
                        questionMarks.Append("?");
                        if (i < count - 1)
                        {
                            questionMarks.Append(", ");
                        }
                    }

                    var values = questionMarks.ToString();
                    await stmt.PrepareAsync($"insert into ? using all_type tags(?) values({values})");
                    var isInsert = stmt.IsInsert();
                    Assert.True(isInsert);
                    await stmt.SetTableNameAsync("t1");
                    await stmt.SetTagsAsync(new object[] { "{\"a\":\"b\"}" });
                    await stmt.BindRowAsync(data[0]);
                    await stmt.BindRowAsync(data[1]);
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    var affected = stmt.Affected();
                    Assert.Equal((long)2, affected);
                    await stmt.PrepareAsync("select * from all_type where ts >= ? order by ts asc");
                    isInsert = stmt.IsInsert();
                    Assert.False(isInsert);
                    await stmt.BindRowAsync(new object[] { data[0][0]! });
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    using (var rows = await stmt.ResultAsync())
                    {
                        this.AssertColumn(rows);
                        await this.AssertValue(rows, data);
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }


        private async Task StmtBindColumnsAsyncTest(string connectString, string db, TDenginePrecision precision)
        {
            var data = this.GenerateValue(precision, out _);
            var transposedData = TransposeToTypedArrays(data);

            var builder =
                new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}", ReqId.GetReqId());
                    await client.ExecAsync($"create database {db} precision '{PrecisionString(precision)}'", ReqId.GetReqId());
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync(this._createTableSql);
                    var stmt = await client.StmtInitAsync(ReqId.GetReqId());
                    await stmt.PrepareAsync("insert into ? using all_type tags(?) values(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)");
                    var isInsert = stmt.IsInsert();
                    Assert.True(isInsert);
                    await stmt.SetTableNameAsync("t1");
                    await stmt.SetTagsAsync(new object[] { "{\"a\":\"b\"}" });
                    var fields = await stmt.GetColFieldsAsync();
                    await stmt.BindColumnAsync(fields, transposedData);
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    var affected = stmt.Affected();
                    Assert.Equal((long)2, affected);
                    await stmt.PrepareAsync("select * from all_type where ts >= ? order by ts asc");
                    isInsert = stmt.IsInsert();
                    Assert.False(isInsert);
                    await stmt.BindRowAsync(new object[] { data[0][0]! });
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    using (var result = await stmt.ResultAsync())
                    {
                        this.AssertColumn(result);
                        await this.AssertValue(result, data);
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }


        private async Task VarbinaryAsyncTest(string connectString, string db)
        {
            DateTime dateTime = DateTime.Now;
            var ts = (dateTime.ToUniversalTime().Ticks - TDengineConstant.TimeZero.Ticks) * 100;
            var now = TDengineConstant.ConvertTimeToDatetime(ts, TDenginePrecision.TSDB_TIME_PRECISION_NANO);
            var builder =
                new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}", ReqId.GetReqId());
                    await client.ExecAsync($"create database {db} precision 'ns'");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table if not exists test_varbinary(ts timestamp,c1 varbinary(65517))");
                    var stmt = await client.StmtInitAsync(ReqId.GetReqId());
                    await stmt.PrepareAsync("insert into test_varbinary values(?,?)");
                    var isInsert = stmt.IsInsert();
                    Assert.True(isInsert);
                    var fields = await stmt.GetColFieldsAsync();
                    var size = 65517;
                    var data = new byte[size];
                    for (int i = 0; i < size; i++)
                    {
                        data[i] = (byte)'a';
                    }

                    await stmt.BindColumnAsync(fields, new DateTime[] { now }, new byte[][] { data });
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    var affected = stmt.Affected();
                    Assert.Equal((long)1, affected);
                    await stmt.PrepareAsync("select * from test_varbinary where c1 = ?");
                    await stmt.BindRowAsync(new object[] { data });
                    await stmt.AddBatchAsync();
                    await stmt.ExecAsync();
                    using (var resut = await stmt.ResultAsync())
                    {
                        var haveNext = await resut.ReadAsync();
                        Assert.True(haveNext);
                        Assert.Equal(now, resut.GetValue(0));
                        Assert.Equal(data, resut.GetValue(1));
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }


        private async Task InfluxDBAsyncTest(string connectString, string db)
        {
            var builder =
                new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision 'ns'");
                    await client.ExecAsync($"use {db}");
                    var data =
                        @"http_response,host=host161,method=GET,result=success,server=http://192.168.1.18,status_code=404 response_time=0.003226372,http_response_code=404i,content_length=19i,result_type=""success"",result_code=0i 1648090640000000000
request_histogram_latency_seconds_max,aaa=bb,api_range=all,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
process_files_max_files,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=10240 1648090640000000000
request_timer_seconds,host=host161,quantile=0.5,url=http://192.168.17.148:8080/actuator/prometheus count=0,sum=0 1648090640000000000
request_timer_seconds,host=host161,quantile=0.9,url=http://192.168.17.148:8080/actuator/prometheus count=0,sum=0 1648090640000000000
request_timer_seconds,host=host161,quantile=0.95,url=http://192.168.17.148:8080/actuator/prometheus count=0,sum=0 1648090640000000000
request_timer_seconds,host=host161,quantile=0.99,url=http://192.168.17.148:8080/actuator/prometheus count=0,sum=0 1648090640000000000
request_timer_seconds,host=host161,url=http://192.168.17.148:8080/actuator/prometheus 0.223696211=0,0.016777216=0,0.178956969=0,0.156587348=0,0.2=0,0.626349396=0,0.015379112=0,5=0,0.089478485=0,0.357913941=0,5.726623061=0,0.008388607=0,0.894784851=0,0.006990506=0,3.937053352=0,0.001=0,0.061516456=0,0.134217727=0,1.431655765=0,0.005592405=0,0.984263336=0,0.001398101=0,3.22122547=0,0.033554431=0,0.805306366=0,0.002446676=0,0.003844776=0,0.20132659=0,1.073741824=0,0.022369621=0,1=0,0.002796201=0,1.789569706=0,0.001048576=0,0.246065832=0,0.050331646=0,4.294967296=0,8.589934591=0,0.536870911=0,0.447392426=0,2.505397588=0,10=0,0.013981011=0,0.003495251=0,0.044739241=0,2.863311529=0,0.039146836=0,0.268435456=0,sum=0,3.579139411=0,7.158278826=0,0.011184809=0,0.01258291=0,0.1=0,0.003145726=0,0.055924051=0,0.067108864=0,0.004194304=0,0.001747626=0,0.002097151=0,2.147483647=0,count=0,0.715827881=0,0.009786708=0,0.111848106=0,0.027962026=0,+Inf=0 1648090640000000000
executor_completed_tasks_total,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
jvm_memory_committed_bytes,area=heap,host=host161,id=PS\ Survivor\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=4718592 1648090640000000000
jvm_memory_committed_bytes,area=heap,host=host161,id=PS\ Old\ Gen,url=http://192.168.17.148:8080/actuator/prometheus gauge=100139008 1648090640000000000
jvm_memory_committed_bytes,area=heap,host=host161,id=PS\ Eden\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=123207680 1648090640000000000
jvm_memory_committed_bytes,area=nonheap,host=host161,id=Metaspace,url=http://192.168.17.148:8080/actuator/prometheus gauge=44998656 1648090640000000000
jvm_memory_committed_bytes,area=nonheap,host=host161,id=Code\ Cache,url=http://192.168.17.148:8080/actuator/prometheus gauge=8847360 1648090640000000000
jvm_memory_committed_bytes,area=nonheap,host=host161,id=Compressed\ Class\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=6463488 1648090640000000000
executor_active_threads,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
tomcat_sessions_active_max_sessions,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
system_cpu_count,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=8 1648090640000000000
logback_events_total,host=host161,level=warn,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
logback_events_total,host=host161,level=debug,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
logback_events_total,host=host161,level=error,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
logback_events_total,host=host161,level=trace,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
logback_events_total,host=host161,level=info,url=http://192.168.17.148:8080/actuator/prometheus counter=7 1648090640000000000
application_ready_time_seconds,host=host161,main_application_class=cn.iospider.actuatormicrometer.ActuatorMicrometerApplication,url=http://192.168.17.148:8080/actuator/prometheus gauge=28.542 1648090640000000000
jvm_buffer_total_capacity_bytes,host=host161,id=direct,url=http://192.168.17.148:8080/actuator/prometheus gauge=57345 1648090640000000000
jvm_buffer_total_capacity_bytes,host=host161,id=mapped,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_threads_live_threads,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=41 1648090640000000000
jvm_gc_max_data_size_bytes,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=2863661056 1648090640000000000
executor_pool_max_threads,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=2147483647 1648090640000000000
jvm_gc_overhead_percent,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0.00010333333333333333 1648090640000000000
http_server_requests_seconds_max,exception=None,host=host161,method=GET,outcome=SUCCESS,status=200,uri=/actuator/prometheus,url=http://192.168.17.148:8080/actuator/prometheus gauge=0.008994315 1648090640000000000
http_server_requests_seconds_max,exception=None,host=host161,method=GET,outcome=CLIENT_ERROR,status=404,uri=/**,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
tomcat_sessions_rejected_sessions_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
request_histogram_latency_seconds,aaa=bb,api_range=all,host=host161,url=http://192.168.17.148:8080/actuator/prometheus count=0,sum=0 1648090640000000000
disk_free_bytes,host=host161,path=/Users/jtlian/Downloads/actuator-micrometer/.,url=http://192.168.17.148:8080/actuator/prometheus gauge=77683585024 1648090640000000000
process_cpu_usage,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0.0005609754336738071 1648090640000000000
jvm_threads_peak_threads,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=42 1648090640000000000
jvm_gc_memory_allocated_bytes_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=271541440 1648090640000000000
jvm_gc_live_data_size_bytes,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=14251648 1648090640000000000
jvm_memory_used_bytes,area=heap,host=host161,id=PS\ Survivor\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=4565576 1648090640000000000
jvm_memory_used_bytes,area=heap,host=host161,id=PS\ Old\ Gen,url=http://192.168.17.148:8080/actuator/prometheus gauge=14268032 1648090640000000000
jvm_memory_used_bytes,area=heap,host=host161,id=PS\ Eden\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=16630104 1648090640000000000
jvm_memory_used_bytes,area=nonheap,host=host161,id=Metaspace,url=http://192.168.17.148:8080/actuator/prometheus gauge=41165008 1648090640000000000
jvm_memory_used_bytes,area=nonheap,host=host161,id=Code\ Cache,url=http://192.168.17.148:8080/actuator/prometheus gauge=8792832 1648090640000000000
jvm_memory_used_bytes,area=nonheap,host=host161,id=Compressed\ Class\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=5735248 1648090640000000000
jvm_buffer_count_buffers,host=host161,id=direct,url=http://192.168.17.148:8080/actuator/prometheus gauge=9 1648090640000000000
jvm_buffer_count_buffers,host=host161,id=mapped,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
application_started_time_seconds,host=host161,main_application_class=cn.iospider.actuatormicrometer.ActuatorMicrometerApplication,url=http://192.168.17.148:8080/actuator/prometheus gauge=28.535 1648090640000000000
process_start_time_seconds,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=1648087193.449 1648090640000000000
jvm_memory_usage_after_gc_percent,area=heap,host=host161,pool=long-lived,url=http://192.168.17.148:8080/actuator/prometheus gauge=0.004982444402805749 1648090640000000000
system_cpu_usage,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0.11106101593026751 1648090640000000000
tomcat_sessions_active_current_sessions,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
executor_queue_remaining_tasks,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=2147483647 1648090640000000000
jvm_threads_daemon_threads,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=37 1648090640000000000
process_uptime_seconds,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=3446.817 1648090640000000000
tomcat_sessions_alive_max_seconds,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
executor_queued_tasks,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
request_timer_seconds_max,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
tomcat_sessions_created_sessions_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
jvm_threads_states_threads,host=host161,state=runnable,url=http://192.168.17.148:8080/actuator/prometheus gauge=17 1648090640000000000
jvm_threads_states_threads,host=host161,state=blocked,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_threads_states_threads,host=host161,state=waiting,url=http://192.168.17.148:8080/actuator/prometheus gauge=19 1648090640000000000
jvm_threads_states_threads,host=host161,state=timed-waiting,url=http://192.168.17.148:8080/actuator/prometheus gauge=5 1648090640000000000
jvm_threads_states_threads,host=host161,state=new,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_threads_states_threads,host=host161,state=terminated,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
process_files_open_files,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=119 1648090640000000000
jvm_memory_max_bytes,area=heap,host=host161,id=PS\ Survivor\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=4718592 1648090640000000000
jvm_memory_max_bytes,area=heap,host=host161,id=PS\ Old\ Gen,url=http://192.168.17.148:8080/actuator/prometheus gauge=2863661056 1648090640000000000
jvm_memory_max_bytes,area=heap,host=host161,id=PS\ Eden\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=1411907584 1648090640000000000
jvm_memory_max_bytes,area=nonheap,host=host161,id=Metaspace,url=http://192.168.17.148:8080/actuator/prometheus gauge=-1 1648090640000000000
jvm_memory_max_bytes,area=nonheap,host=host161,id=Code\ Cache,url=http://192.168.17.148:8080/actuator/prometheus gauge=251658240 1648090640000000000
jvm_memory_max_bytes,area=nonheap,host=host161,id=Compressed\ Class\ Space,url=http://192.168.17.148:8080/actuator/prometheus gauge=1073741824 1648090640000000000
executor_pool_size_threads,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
disk_total_bytes,host=host161,path=/Users/jtlian/Downloads/actuator-micrometer/.,url=http://192.168.17.148:8080/actuator/prometheus gauge=328000839680 1648090640000000000
http_server_requests_seconds,exception=None,host=host161,method=GET,outcome=SUCCESS,status=200,uri=/actuator/prometheus,url=http://192.168.17.148:8080/actuator/prometheus count=7,sum=0.120204066 1648090640000000000
http_server_requests_seconds,exception=None,host=host161,method=GET,outcome=CLIENT_ERROR,status=404,uri=/**,url=http://192.168.17.148:8080/actuator/prometheus count=4,sum=0.019408184 1648090640000000000
jvm_buffer_memory_used_bytes,host=host161,id=direct,url=http://192.168.17.148:8080/actuator/prometheus gauge=57346 1648090640000000000
jvm_buffer_memory_used_bytes,host=host161,id=mapped,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_gc_memory_promoted_bytes_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=3055728 1648090640000000000
jvm_classes_loaded_classes,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=8526 1648090640000000000
system_load_average_1m,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=3.10107421875 1648090640000000000
tomcat_sessions_expired_sessions_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
executor_pool_core_threads,host=host161,name=applicationTaskExecutor,url=http://192.168.17.148:8080/actuator/prometheus gauge=8 1648090640000000000
jvm_classes_unloaded_classes_total,host=host161,url=http://192.168.17.148:8080/actuator/prometheus counter=0 1648090640000000000
jvm_gc_pause_seconds,action=end\ of\ major\ GC,cause=Metadata\ GC\ Threshold,host=host161,url=http://192.168.17.148:8080/actuator/prometheus count=1,sum=0.037 1648090640000000000
jvm_gc_pause_seconds,action=end\ of\ minor\ GC,cause=Metadata\ GC\ Threshold,host=host161,url=http://192.168.17.148:8080/actuator/prometheus count=1,sum=0.005 1648090640000000000
jvm_gc_pause_seconds,action=end\ of\ minor\ GC,cause=Allocation\ Failure,host=host161,url=http://192.168.17.148:8080/actuator/prometheus count=2,sum=0.041 1648090640000000000
jvm_gc_pause_seconds_max,action=end\ of\ major\ GC,cause=Metadata\ GC\ Threshold,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_gc_pause_seconds_max,action=end\ of\ minor\ GC,cause=Metadata\ GC\ Threshold,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000
jvm_gc_pause_seconds_max,action=end\ of\ minor\ GC,cause=Allocation\ Failure,host=host161,url=http://192.168.17.148:8080/actuator/prometheus gauge=0 1648090640000000000";
                    await client.SchemalessInsertAsync(new string[] { data }, TDengineSchemalessProtocol.TSDB_SML_LINE_PROTOCOL,
                        TDengineSchemalessPrecision.TSDB_SML_TIMESTAMP_NANO_SECONDS, 0, ReqId.GetReqId());
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }

        private async Task TelnetAsyncTest(string connectString, string db)
        {
            var builder =
                new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision 'ns'");
                    await client.ExecAsync($"use {db}");
                    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    var data = new[]
                    {
                        $"sys_if_bytes_out {timestamp} 1.3E3 host=web01 interface=eth0",
                        $"sys_procs_running {timestamp} 42 host=web01",
                    };
                    await client.SchemalessInsertAsync(data, TDengineSchemalessProtocol.TSDB_SML_TELNET_PROTOCOL,
                        TDengineSchemalessPrecision.TSDB_SML_TIMESTAMP_NOT_CONFIGURED, 0, ReqId.GetReqId());
                    foreach (var (metric, expected) in new[] { ("sys_if_bytes_out", 1300d), ("sys_procs_running", 42d) })
                    {
                        await using var rows = await client.QueryAsync($"select * from {metric}");
                        Assert.True(await rows.ReadAsync());
                        Assert.Equal(timestamp, rows.GetDateTimeOffset(0).ToUnixTimeSeconds());
                        Assert.Equal(expected, rows.GetDouble(1));
                        Assert.False(await rows.ReadAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }

        private async Task SMLJsonAsyncTest(string connectString, string db)
        {
            var builder =
                new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision 'ns'");
                    await client.ExecAsync($"use {db}");
                    var data = new string[]
                    {
                        @"{
    ""metric"": ""sys"",
    ""timestamp"": 1692346407,
    ""value"": 18,
    ""tags"": {
       ""host"": ""web01"",
       ""dc"": ""lga""
    }
}"
                    };
                    await client.SchemalessInsertAsync(data, TDengineSchemalessProtocol.TSDB_SML_JSON_PROTOCOL,
                        TDengineSchemalessPrecision.TSDB_SML_TIMESTAMP_NOT_CONFIGURED, 0, ReqId.GetReqId());
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    await client.ExecAsync($"drop database if exists {db}");
                }
            }
        }

        private async Task ConnectionAvailableAsyncTest(string connectString)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                Assert.True(client.ConnectionAvailable());
            }
        }

        private async Task OpenWithCancelledTokenAsyncTest(string connectString)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => DbDriver.OpenAsync(builder, cts.Token));
            }
        }

        private async Task CancelledOperationsDoNotBreakConnectionAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_cancelled_ops(ts timestamp, c1 int)");

                    using (var cts = new CancellationTokenSource())
                    {
                        cts.Cancel();
                        await Assert.ThrowsAnyAsync<OperationCanceledException>(
                            () => client.ExecAsync("insert into test_cancelled_ops values(now, 1)", cts.Token));
                        await Assert.ThrowsAnyAsync<OperationCanceledException>(
                            () => client.QueryAsync("select c1 from test_cancelled_ops", cts.Token));
                        await Assert.ThrowsAnyAsync<OperationCanceledException>(
                            () => client.StmtInitAsync(cts.Token));
                    }

                    Assert.True(client.ConnectionAvailable());
                    await client.ExecAsync("insert into test_cancelled_ops values(now, 2)");
                    using (var rows = await client.QueryAsync("select c1 from test_cancelled_ops"))
                    {
                        Assert.True(await rows.ReadAsync());
                        Assert.Equal(2, rows.GetInt32(0));
                        Assert.False(await rows.ReadAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task UnicodeSqlPayloadAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_unicode_sql(ts timestamp, c1 nchar(64), c2 binary(64))");
                    await client.ExecAsync("insert into test_unicode_sql values(now, '涛思数据', 'TDengine涛思数据')");

                    using (var rows = await client.QueryAsync("select c1, c2 from test_unicode_sql where c1 = '涛思数据'"))
                    {
                        Assert.True(await rows.ReadAsync());
                        Assert.Equal("涛思数据", rows.GetString(0));
                        Assert.Equal(Encoding.UTF8.GetBytes("TDengine涛思数据"), rows.GetValue(1));
                        Assert.False(await rows.ReadAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task ConcurrentQueryAndFetchAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_async_concurrent(ts timestamp, c1 int, c2 binary(32))");

                    var insertTasks = new[]
                    {
                        client.ExecAsync("insert into test_async_concurrent values(now, 1, 'first')"),
                        client.ExecAsync("insert into test_async_concurrent values(now + 1a, 2, 'second')")
                    };
                    var affectedRows = await Task.WhenAll(insertTasks);
                    Assert.All(affectedRows, affected => Assert.Equal(1, affected));

                    var firstQuery = client.QueryAsync("select c1, c2 from test_async_concurrent where c1 = 1");
                    var secondQuery = client.QueryAsync("select c1, c2 from test_async_concurrent where c1 = 2");
                    var rows = await Task.WhenAll(firstQuery, secondQuery);

                    await AssertSingleConcurrentRow(rows[0], 1, "first");
                    await AssertSingleConcurrentRow(rows[1], 2, "second");
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private static async Task AssertSingleConcurrentRow(IRowsAsync rows, int expectedValue, string expectedText)
        {
            using (rows)
            {
                Assert.True(await rows.ReadAsync());
                Assert.Equal(expectedValue, rows.GetInt32(0));
                Assert.Equal(expectedText, rows.GetString(1));

                var values = new object[rows.FieldCount];
                Assert.Equal(2, rows.GetValues(values));
                Assert.Equal(expectedValue, values[0]);
                Assert.Equal(Encoding.UTF8.GetBytes(expectedText), values[1]);

                Assert.False(await rows.ReadAsync());
            }
        }

        private async Task ConcurrentInsertAndQueryStressAsyncTest(string connectString, string db)
        {
            const int concurrency = 32;
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db} precision 'ns'");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_async_stress(ts timestamp, c1 int, c2 binary(32))");

                    var baseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000000L;
                    var insertTasks = new Task<long>[concurrency];
                    for (var i = 0; i < concurrency; i++)
                    {
                        insertTasks[i] = client.ExecAsync(
                            $"insert into test_async_stress values({baseTimestamp + i}, {i}, 'value_{i}')");
                    }

                    var affectedRows = await Task.WhenAll(insertTasks);
                    Assert.All(affectedRows, affected => Assert.Equal(1, affected));

                    using (var countRows = await client.QueryAsync("select count(*) from test_async_stress"))
                    {
                        Assert.True(await countRows.ReadAsync());
                        Assert.Equal(concurrency, countRows.GetInt64(0));
                    }

                    var queryTasks = new Task<IRowsAsync>[concurrency];
                    for (var i = 0; i < concurrency; i++)
                    {
                        queryTasks[i] = client.QueryAsync(
                            $"select c1, c2 from test_async_stress where c1 = {i}");
                    }

                    var queryRows = await Task.WhenAll(queryTasks);
                    var readTasks = new Task[concurrency];
                    for (var i = 0; i < concurrency; i++)
                    {
                        readTasks[i] = AssertSingleConcurrentRow(queryRows[i], i, $"value_{i}");
                    }

                    await Task.WhenAll(readTasks);
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private Task RowsMetadataPrecisionScaleAsyncTest()
        {
            var result = new WSQueryResp
            {
                FieldsCount = 2,
                FieldsNames = new[] { "c_decimal", "c_plain" },
                FieldsTypes = new[]
                {
                    (byte)TDengineDataType.TSDB_DATA_TYPE_DECIMAL64,
                    (byte)TDengineDataType.TSDB_DATA_TYPE_INT
                },
                FieldsLengths = new long[] { 8, 4 },
                FieldsPrecisions = new byte[] { 18 },
                FieldsScales = new byte[] { 6 },
                Precision = (int)TDenginePrecision.TSDB_TIME_PRECISION_MILLI
            };

            using (var rows = new WSRowsAsync(1, result, WSRowsAsync.TestFetchRawBlockAccessor.Instance,
                       (_, _) => Task.FromResult(Array.Empty<byte>()), TimeZoneInfo.Utc))
            {
                Assert.Equal(18, rows.GetFieldPrecision(0));
                Assert.Equal(6, rows.GetFieldScale(0));
                Assert.Equal(0, rows.GetFieldPrecision(1));
                Assert.Equal(0, rows.GetFieldScale(1));
            }

            return Task.CompletedTask;
        }

        private async Task RowsCancelledReadPreservesInFlightFetchAsyncTest()
        {
            var result = CreateSingleIntRowsMeta();
            var fetchTcs = CreateByteArrayTaskCompletionSource();
            var fetchCount = 0;
            using (var rows = new WSRowsAsync(1, result, WSRowsAsync.TestFetchRawBlockAccessor.Instance,
                   (id, token) =>
                   {
                       Interlocked.Increment(ref fetchCount);
                       Assert.False(token.IsCancellationRequested);
                       return fetchTcs.Task;
                   }, TimeZoneInfo.Utc))
            using (var cts = new CancellationTokenSource())
            {
                var readTask = rows.ReadAsync(cts.Token);
                cts.Cancel();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => readTask);
                Assert.Equal(1, fetchCount);

                fetchTcs.SetResult(CreateSingleIntFetchBlock(42));
                Assert.True(await rows.ReadAsync());
                Assert.Equal(42, rows.GetInt32(0));
                Assert.Equal(1, fetchCount);
            }
        }

        private async Task RowsDisposeCancelsInFlightFetchAsyncTest()
        {
            var result = CreateSingleIntRowsMeta();
            var fetchStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var fetchCancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (var rows = new WSRowsAsync(1, result, WSRowsAsync.TestFetchRawBlockAccessor.Instance,
                       (id, token) =>
                       {
                           fetchStarted.SetResult(true);
                           token.Register(state =>
                           {
                               ((TaskCompletionSource<bool>)state!).TrySetResult(true);
                           }, fetchCancelled);
                           return Task.Delay(TimeSpan.FromMinutes(5), token).ContinueWith(_ => new byte[0],
                               TaskScheduler.Default);
                       }, TimeZoneInfo.Utc))
            {
                var readTask = rows.ReadAsync();
                await fetchStarted.Task;

                rows.Dispose();

                var completed = await Task.WhenAny(fetchCancelled.Task, Task.Delay(TimeSpan.FromSeconds(2)));
                Assert.Same(fetchCancelled.Task, completed);
                await Assert.ThrowsAsync<ObjectDisposedException>(async () => await readTask);
            }
        }

        private async Task RowsInvalidFetchBlockThrowsProtocolErrorAsyncTest()
        {
            var result = CreateSingleIntRowsMeta();
            using (var rows = new WSRowsAsync(1, result, WSRowsAsync.TestFetchRawBlockAccessor.Instance,
                       (id, token) => Task.FromResult(new byte[10]), TimeZoneInfo.Utc))
            {
                await Assert.ThrowsAsync<InvalidDataException>(() => rows.ReadAsync());
            }
        }

        private async Task UpdateRowsReadAsyncReturnsFalseTest()
        {
            using (var rows = new WSRowsAsync(1))
            {
                Assert.False(rows.HasRows);
                Assert.Equal(1, rows.AffectRows);
                Assert.False(await rows.ReadAsync());
            }
        }

        private static WSQueryResp CreateSingleIntRowsMeta()
        {
            return new WSQueryResp
            {
                FieldsCount = 1,
                FieldsNames = new[] { "c1" },
                FieldsTypes = new[] { (byte)TDengineDataType.TSDB_DATA_TYPE_INT },
                FieldsLengths = new long[] { 4 },
                FieldsPrecisions = new byte[] { 0 },
                FieldsScales = new byte[] { 0 },
                Precision = (int)TDenginePrecision.TSDB_TIME_PRECISION_MILLI
            };
        }

        private static byte[] CreateSingleIntFetchBlock(int value)
        {
            const int rawBlockOffset = 55;
            const int rawBlockLength = 42;
            var bytes = new byte[rawBlockOffset + rawBlockLength];
            WriteUInt16(bytes, 16, 1);
            WriteUInt32(bytes, 34, 0);
            WriteUInt32(bytes, 38, 0);
            WriteUInt64(bytes, 42, 1);
            bytes[50] = 0;
            WriteUInt32(bytes, 51, rawBlockLength);
            WriteUInt32(bytes, rawBlockOffset + 0, 1);
            WriteUInt32(bytes, rawBlockOffset + 4, rawBlockLength);
            WriteUInt32(bytes, rawBlockOffset + 8, 1);
            WriteUInt32(bytes, rawBlockOffset + 12, 1);
            WriteUInt32(bytes, rawBlockOffset + 16, 0);
            WriteUInt64(bytes, rawBlockOffset + 20, 0);
            bytes[rawBlockOffset + 28] = (byte)TDengineDataType.TSDB_DATA_TYPE_INT;
            WriteUInt32(bytes, rawBlockOffset + 29, 4);
            WriteUInt32(bytes, rawBlockOffset + 33, 4);
            WriteUInt32(bytes, rawBlockOffset + 38, (uint)value);
            return bytes;
        }

        private static TaskCompletionSource<byte[]> CreateByteArrayTaskCompletionSource()
        {
#if NET5_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            return new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
#else
            return new TaskCompletionSource<byte[]>();
#endif
        }

        private static void WriteUInt16(byte[] bytes, int offset, ushort value)
        {
            bytes[offset] = (byte)value;
            bytes[offset + 1] = (byte)(value >> 8);
        }

        private static void WriteUInt32(byte[] bytes, int offset, uint value)
        {
            bytes[offset] = (byte)value;
            bytes[offset + 1] = (byte)(value >> 8);
            bytes[offset + 2] = (byte)(value >> 16);
            bytes[offset + 3] = (byte)(value >> 24);
        }

        private static void WriteUInt32(byte[] bytes, int offset, int value)
        {
            WriteUInt32(bytes, offset, (uint)value);
        }

        private static void WriteUInt64(byte[] bytes, int offset, ulong value)
        {
            bytes[offset] = (byte)value;
            bytes[offset + 1] = (byte)(value >> 8);
            bytes[offset + 2] = (byte)(value >> 16);
            bytes[offset + 3] = (byte)(value >> 24);
            bytes[offset + 4] = (byte)(value >> 32);
            bytes[offset + 5] = (byte)(value >> 40);
            bytes[offset + 6] = (byte)(value >> 48);
            bytes[offset + 7] = (byte)(value >> 56);
        }

        private async Task RowsDisposeIsIdempotentAndRejectsReadsAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_rows_dispose(ts timestamp, c1 int)");
                    await client.ExecAsync("insert into test_rows_dispose values(now, 1)");

                    var rows = await client.QueryAsync("select c1 from test_rows_dispose");
                    Assert.True(await rows.ReadAsync());
                    rows.Dispose();
                    rows.Dispose();

                    await Assert.ThrowsAsync<ObjectDisposedException>(() => rows.ReadAsync());
                    Assert.Throws<ObjectDisposedException>(() => rows.GetInt32(0));
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task ReadCancellationDoesNotCompleteRowsAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_read_cancel(ts timestamp, c1 int)");
                    await client.ExecAsync("insert into test_read_cancel values(now, 42)");

                    using (var rows = await client.QueryAsync("select c1 from test_read_cancel"))
                    using (var cts = new CancellationTokenSource())
                    {
                        cts.Cancel();
                        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rows.ReadAsync(cts.Token));

                        Assert.True(await rows.ReadAsync());
                        Assert.Equal(42, rows.GetInt32(0));
                        Assert.False(await rows.ReadAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task StmtDisposeIsIdempotentAndRejectsUseAsyncTest(string connectString)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                var stmt = await client.StmtInitAsync();
                stmt.Dispose();
                stmt.Dispose();

                await Assert.ThrowsAsync<ObjectDisposedException>(() => stmt.PrepareAsync("select 1"));
                Assert.Throws<ObjectDisposedException>(() => stmt.IsInsert());
            }
        }

        private async Task StmtExecFailureResetsExecutedStateAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            var client = await DbDriver.OpenAsync(builder);
            try
            {
                await client.ExecAsync($"drop database if exists {db}");
                await client.ExecAsync($"create database {db}");
                await client.ExecAsync($"use {db}");
                await client.ExecAsync("create table test_stmt_failure(ts timestamp, c1 int)");

                var stmt = await client.StmtInitAsync();
                try
                {
                    await stmt.PrepareAsync("insert into test_stmt_failure values(?,?)");
                    await stmt.BindRowAsync(new object[] { DateTime.UtcNow, 7 });
                    await stmt.AddBatchAsync();

                    client.Dispose();

                    await Assert.ThrowsAnyAsync<Exception>(() => stmt.ExecAsync());
                    await Assert.ThrowsAsync<InvalidOperationException>(() => stmt.ResultAsync());
                }
                finally
                {
                    stmt.Dispose();
                }
            }
            catch (Exception e)
            {
                _output.WriteLine(e.ToString());
                throw;
            }
            finally
            {
                client.Dispose();
                using (var cleanupClient = await DbDriver.OpenAsync(builder))
                {
                    if (cleanupClient.ConnectionAvailable())
                    {
                        await cleanupClient.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task StmtMultipleAddBatchDirectTableAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_stmt_multi_batch(ts timestamp, c1 int)");

                    using (var stmt = await client.StmtInitAsync())
                    {
                        await stmt.PrepareAsync("insert into test_stmt_multi_batch values(?,?)");
                        await stmt.BindRowAsync(new object[] { DateTime.UtcNow, 1 });
                        await stmt.AddBatchAsync();
                        await stmt.BindRowAsync(new object[] { DateTime.UtcNow.AddMilliseconds(1), 2 });
                        await stmt.AddBatchAsync();
                        await stmt.ExecAsync();
                        Assert.Equal(2, stmt.Affected());
                    }

                    using (var rows = await client.QueryAsync("select c1 from test_stmt_multi_batch order by c1"))
                    {
                        Assert.True(await rows.ReadAsync());
                        Assert.Equal(1, rows.GetInt32(0));
                        Assert.True(await rows.ReadAsync());
                        Assert.Equal(2, rows.GetInt32(0));
                        Assert.False(await rows.ReadAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private static async Task StmtReprepareAfterDisconnectAsyncTest(string connectString)
        {
            var db = "ws_reprepare_" + Guid.NewGuid().ToString("N");
            var builder = new ConnectionStringBuilder(connectString) { Pooling = false, AutoReconnect = true };
            await using var admin = await DbDriver.OpenAsync(builder);
            await admin.ExecAsync($"create database {db} precision 'ms'");
            try
            {
                builder.Database = db;
                await using var client = new WSClientAsync(builder);
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var token = deadline.Token;
                await client.ConnectAsync(token);
                await client.ExecAsync("create table readings(ts timestamp, v int)", token);
                await using var stmt = await client.StmtInitAsync(token);
                await stmt.PrepareAsync("insert into readings values(?, ?)", token);
                var fields = await stmt.GetColFieldsAsync(token);
                var start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                for (var round = 0; round < 2; round++)
                {
                    var timestamps = new[] { start + round * 2, start + round * 2 + 1 };
                    var values = new int?[] { 101 + round, null };
                    await stmt.BindColumnAsync(fields, token, timestamps, values);
                    await stmt.AddBatchAsync(token);
                    Array.Clear(timestamps);
                    Array.Clear(values);

                    // Only abort this test's transport, before any write reaches the server.
                    var old = await client.TryReconnectOrGetConnectionAsync(null!, token);
                    await old.InvalidateAsync();
                    Assert.False(client.ConnectionAvailable());
                    if (round == 1)
                    {
                        var recovered = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ =>
                            client.TryReconnectOrGetConnectionAsync(old, token)));
                        Assert.All(recovered, connection => Assert.Same(recovered[0], connection));
                    }

                    await stmt.ExecAsync(token);
                    Assert.Equal(2, stmt.Affected());
                    Assert.NotSame(old, await client.TryReconnectOrGetConnectionAsync(null!, token));
                }

                await using var rows = await admin.QueryAsync($"select ts, v from {db}.readings order by ts", token);
                for (var i = 0; i < 4; i++)
                {
                    Assert.True(await rows.ReadAsync(token));
                    Assert.Equal(start + i, rows.GetDateTimeOffset(0).ToUnixTimeMilliseconds());
                    if ((i & 1) == 0) Assert.Equal(101 + i / 2, rows.GetInt32(1));
                    else Assert.True(rows.IsDBNull(1));
                }
                Assert.False(await rows.ReadAsync(token));
            }
            finally
            {
                await admin.ExecAsync($"drop database if exists {db}");
            }
        }

        private async Task StmtAddBatchResetsColumnStateAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var client = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await client.ExecAsync($"drop database if exists {db}");
                    await client.ExecAsync($"create database {db}");
                    await client.ExecAsync($"use {db}");
                    await client.ExecAsync("create table test_stmt_add_batch_state(ts timestamp, c1 int)");

                    using (var stmt = await client.StmtInitAsync())
                    {
                        await stmt.PrepareAsync("insert into test_stmt_add_batch_state values(?,?)");
                        await stmt.BindRowAsync(new object[] { DateTime.UtcNow, 1 });
                        await stmt.AddBatchAsync();

                        await Assert.ThrowsAsync<InvalidOperationException>(() => stmt.AddBatchAsync());
                    }
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
                finally
                {
                    if (client.ConnectionAvailable())
                    {
                        await client.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task ClientDisposeDoesNotHangWithOpenRowsAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            var client = await DbDriver.OpenAsync(builder);
            try
            {
                await client.ExecAsync($"drop database if exists {db}");
                await client.ExecAsync($"create database {db}");
                await client.ExecAsync($"use {db}");
                await client.ExecAsync("create table test_client_dispose(ts timestamp, c1 int)");
                await client.ExecAsync("insert into test_client_dispose values(now, 1)");

                var rows = await client.QueryAsync("select c1 from test_client_dispose");
                var stopwatch = Stopwatch.StartNew();
                client.Dispose();
                stopwatch.Stop();

                Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10),
                    $"Client dispose took {stopwatch.Elapsed}.");
                await Assert.ThrowsAnyAsync<Exception>(() => rows.ReadAsync());
            }
            catch (Exception e)
            {
                _output.WriteLine(e.ToString());
                throw;
            }
            finally
            {
                client.Dispose();
                using (var cleanupClient = await DbDriver.OpenAsync(builder))
                {
                    if (cleanupClient.ConnectionAvailable())
                    {
                        await cleanupClient.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task ClientRepeatedDisposeAfterQueryAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var setupClient = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await setupClient.ExecAsync($"drop database if exists {db}");
                    await setupClient.ExecAsync($"create database {db}");
                    await setupClient.ExecAsync($"use {db}");
                    await setupClient.ExecAsync("create table test_repeated_dispose(ts timestamp, c1 int)");
                    await setupClient.ExecAsync("insert into test_repeated_dispose values(now, 1)");
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
            }

            try
            {
                for (var i = 0; i < 20; i++)
                {
                    var client = await DbDriver.OpenAsync(builder);
                    var stopwatch = Stopwatch.StartNew();
                    try
                    {
                        await client.ExecAsync($"use {db}");
                        using (var rows = await client.QueryAsync("select c1 from test_repeated_dispose"))
                        {
                            Assert.True(await rows.ReadAsync());
                            Assert.Equal(1, rows.GetInt32(0));
                        }
                    }
                    finally
                    {
                        client.Dispose();
                        stopwatch.Stop();
                    }

                    Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10),
                        $"Repeated client dispose iteration {i} took {stopwatch.Elapsed}.");
                }
            }
            catch (Exception e)
            {
                _output.WriteLine(e.ToString());
                throw;
            }
            finally
            {
                using (var cleanupClient = await DbDriver.OpenAsync(builder))
                {
                    if (cleanupClient.ConnectionAvailable())
                    {
                        await cleanupClient.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private async Task ClientDisposeDoesNotCancelHttpConnectionReceiveAsyncTest(string connectString, string db)
        {
            var builder = new ConnectionStringBuilder(connectString);
            using (var setupClient = await DbDriver.OpenAsync(builder))
            {
                try
                {
                    await setupClient.ExecAsync($"drop database if exists {db}");
                    await setupClient.ExecAsync($"create database {db}");
                    await setupClient.ExecAsync($"use {db}");
                    await setupClient.ExecAsync("create table test_dispose_http_connection(ts timestamp, c1 int)");
                    await setupClient.ExecAsync("insert into test_dispose_http_connection values(now, 1)");
                }
                catch (Exception e)
                {
                    _output.WriteLine(e.ToString());
                    throw;
                }
            }

            Exception? firstChanceHttpCancellation = null;
            void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs args)
            {
                var exception = args.Exception;
                if (!(exception is OperationCanceledException))
                {
                    return;
                }

                var stackTrace = exception.StackTrace;
                if (stackTrace == null ||
                    stackTrace.IndexOf("System.Net.Http.HttpConnection", StringComparison.Ordinal) < 0)
                {
                    return;
                }

                Interlocked.CompareExchange(ref firstChanceHttpCancellation, exception, null);
            }

            AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
            try
            {
                for (var i = 0; i < 10; i++)
                {
                    var client = await DbDriver.OpenAsync(builder);
                    try
                    {
                        await client.ExecAsync($"use {db}");
                        using (var rows = await client.QueryAsync("select c1 from test_dispose_http_connection"))
                        {
                            Assert.True(await rows.ReadAsync());
                            Assert.Equal(1, rows.GetInt32(0));
                        }
                    }
                    finally
                    {
                        client.Dispose();
                    }

                    Assert.Null(firstChanceHttpCancellation);
                }
            }
            catch (Exception e)
            {
                _output.WriteLine(e.ToString());
                throw;
            }
            finally
            {
                AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
                using (var cleanupClient = await DbDriver.OpenAsync(builder))
                {
                    if (cleanupClient.ConnectionAvailable())
                    {
                        await cleanupClient.ExecAsync($"drop database if exists {db}");
                    }
                }
            }
        }

        private void AssertColumn(IRowsAsync result)
        {
            Assert.Equal(1, result.GetOrdinal("c1"));
            var fieldCount = result.FieldCount;
            Assert.Equal(17, fieldCount);
            Assert.Equal("ts", result.GetName(0));
            Assert.Equal("c1", result.GetName(1));
            Assert.Equal("c2", result.GetName(2));
            Assert.Equal("c3", result.GetName(3));
            Assert.Equal("c4", result.GetName(4));
            Assert.Equal("c5", result.GetName(5));
            Assert.Equal("c6", result.GetName(6));
            Assert.Equal("c7", result.GetName(7));
            Assert.Equal("c8", result.GetName(8));
            Assert.Equal("c9", result.GetName(9));
            Assert.Equal("c10", result.GetName(10));
            Assert.Equal("c11", result.GetName(11));
            Assert.Equal("c12", result.GetName(12));
            Assert.Equal("c13", result.GetName(13));
            Assert.Equal("c14", result.GetName(14));
            Assert.Equal("c15", result.GetName(15));
            Assert.Equal("t", result.GetName(16));
            Assert.Equal(-1, result.AffectRows);
        }

        private async Task AssertValue(IRowsAsync rows, object?[][] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                var haveNext = await rows.ReadAsync();
                Assert.True(haveNext);
                for (int j = 0; j < data[i].Length; j++)
                {
                    // this._output.WriteLine($"{data[i][j]}:{rows.GetValue(j)}");
                    Assert.Equal(data[i][j], rows.GetValue(j));
                }

                Assert.Equal(Encoding.UTF8.GetBytes("{\"a\":\"b\"}"), rows.GetValue(data[i].Length));
            }
        }
    }
}
