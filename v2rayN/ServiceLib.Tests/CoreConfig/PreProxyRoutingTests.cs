using AwesomeAssertions;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Models;
using ServiceLib.Services;
using ServiceLib.Services.CoreConfig;
using Xunit;

namespace ServiceLib.Tests.CoreConfig;

public class PreProxyRoutingTests
{
    private static RoutingItem CreatePreProxyRouting(string domain)
    {
        var rules = new List<RulesItem>
        {
            new()
            {
                Id = "r-pre-proxy",
                Enabled = true,
                OutboundTag = Global.PreProxyTag,
                Domain = [domain],
                Remarks = "Bypass landing node via pre-proxy"
            }
        };
        return new RoutingItem
        {
            Id = "rt-pre-proxy",
            Remarks = "TestPreProxy",
            RuleSet = JsonUtils.Serialize(rules)
        };
    }

    [Fact]
    public void Xray_PreProxyRule_OnChainNode_ShouldRouteToFrontEndOutbound()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.Xray);
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var front = CoreConfigTestFactory.CreateSocksNode(ECoreType.Xray, "front1", "flower-front");
        var landing = CoreConfigTestFactory.CreateSocksNode(ECoreType.Xray, "land1", "us-east-res");
        var chain = CoreConfigTestFactory.CreateProxyChainNode(ECoreType.Xray, "c1", "chain", [front.IndexId, landing.IndexId]);

        var context = CoreConfigTestFactory.CreateContext(config, chain, ECoreType.Xray) with
        {
            RoutingItem = CreatePreProxyRouting("domain:mypikpak.com")
        };
        context.AllProxiesMap[front.IndexId] = front;
        context.AllProxiesMap[landing.IndexId] = landing;
        context.AllProxiesMap[chain.IndexId] = chain;

        var result = new CoreConfigV2rayService(context).GenerateClientConfigContent();

        result.Success.Should().BeTrue();
        var cfg = JsonUtils.Deserialize<V2rayConfig>(result.Data!.ToString())!;
        var expectedFrontTag = cfg.outbounds.First(o => o.tag == Global.ProxyTag).streamSettings!.sockopt!.dialerProxy!;
        expectedFrontTag.Should().StartWith("chain-proxy-1-");

        var matchedRule = cfg.routing.rules.FirstOrDefault(r => r.domain != null && r.domain.Contains("domain:mypikpak.com"));
        matchedRule.Should().NotBeNull();
        matchedRule!.outboundTag.Should().Be(expectedFrontTag);
    }

    [Fact]
    public void Xray_PreProxyRule_OnSingleNode_ShouldFallbackToProxy()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.Xray);
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var single = CoreConfigTestFactory.CreateSocksNode(ECoreType.Xray, "single1", "single-node");
        var context = CoreConfigTestFactory.CreateContext(config, single, ECoreType.Xray) with
        {
            RoutingItem = CreatePreProxyRouting("domain:mypikpak.com")
        };

        var result = new CoreConfigV2rayService(context).GenerateClientConfigContent();

        result.Success.Should().BeTrue();
        var cfg = JsonUtils.Deserialize<V2rayConfig>(result.Data!.ToString())!;
        var matchedRule = cfg.routing.rules.FirstOrDefault(r => r.domain != null && r.domain.Contains("domain:mypikpak.com"));
        matchedRule.Should().NotBeNull();
        matchedRule!.outboundTag.Should().Be(Global.ProxyTag);
    }

    [Fact]
    public void Singbox_PreProxyRule_OnChainNode_ShouldRouteToDetourOutbound()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.sing_box);
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var front = CoreConfigTestFactory.CreateSocksNode(ECoreType.sing_box, "front1", "flower-front");
        var landing = CoreConfigTestFactory.CreateSocksNode(ECoreType.sing_box, "land1", "us-east-res");
        var chain = CoreConfigTestFactory.CreateProxyChainNode(ECoreType.sing_box, "c1", "chain", [front.IndexId, landing.IndexId]);

        var context = CoreConfigTestFactory.CreateContext(config, chain, ECoreType.sing_box) with
        {
            RoutingItem = CreatePreProxyRouting("domain:mypikpak.com")
        };
        context.AllProxiesMap[front.IndexId] = front;
        context.AllProxiesMap[landing.IndexId] = landing;
        context.AllProxiesMap[chain.IndexId] = chain;

        var result = new CoreConfigSingboxService(context).GenerateClientConfigContent();

        result.Success.Should().BeTrue();
        var cfg = JsonUtils.Deserialize<SingboxConfig>(result.Data!.ToString())!;
        var expectedFrontTag = cfg.outbounds.First(o => o.tag == Global.ProxyTag).detour!;
        expectedFrontTag.Should().StartWith("chain-proxy-1-");

        var matchedRule = cfg.route.rules.FirstOrDefault(r => r.domain_suffix != null && r.domain_suffix.Contains("mypikpak.com"));
        matchedRule.Should().NotBeNull();
        matchedRule!.outbound.Should().Be(expectedFrontTag);
    }

    [Fact]
    public void Singbox_PreProxyRule_OnSingleNode_ShouldFallbackToProxy()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.sing_box);
        CoreConfigTestFactory.BindAppManagerConfig(config);

        var single = CoreConfigTestFactory.CreateSocksNode(ECoreType.sing_box, "single1", "single-node");
        var context = CoreConfigTestFactory.CreateContext(config, single, ECoreType.sing_box) with
        {
            RoutingItem = CreatePreProxyRouting("domain:mypikpak.com")
        };

        var result = new CoreConfigSingboxService(context).GenerateClientConfigContent();

        result.Success.Should().BeTrue();
        var cfg = JsonUtils.Deserialize<SingboxConfig>(result.Data!.ToString())!;
        var matchedRule = cfg.route.rules.FirstOrDefault(r => r.domain_suffix != null && r.domain_suffix.Contains("mypikpak.com"));
        matchedRule.Should().NotBeNull();
        matchedRule!.outbound.Should().Be(Global.ProxyTag);
    }

    [Fact]
    public async Task UpdateService_CheckUpdateGuiN_ShouldBeDisabled()
    {
        var config = CoreConfigTestFactory.CreateConfig(ECoreType.Xray);
        var messages = new List<(bool Success, string Msg)>();
        var svc = new UpdateService(config, (ok, msg) =>
        {
            messages.Add((ok, msg));
            return Task.CompletedTask;
        });

        await svc.CheckUpdateGuiN(false);

        messages.Should().ContainSingle();
        messages[0].Success.Should().BeFalse();
        messages[0].Msg.Should().Contain("disabled");
    }
}
