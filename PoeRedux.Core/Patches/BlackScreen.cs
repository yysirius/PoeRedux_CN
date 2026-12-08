using LibBundle3.Nodes;
using PoeRedux.Patches.Black;

namespace PoeRedux.Patches;

public class BlackScreen : IPatch
{
    public string Id => "black-screen";
    public string Name => "黑屏";
    public string Description => "游戏画面全黑，实验性";

    public void Collect(DirectoryNode root, PatchPlan plan)
    {
        new Aoc().Collect(root, plan);
        new Env().Collect(root, plan);
        new Epk().Collect(root, plan);
        new Ffx().Collect(root, plan);
        new Hlsl().Collect(root, plan);
        new Mat().Collect(root, plan);
        new Pet().Collect(root, plan);
        new NoCorpse().Collect(root, plan);
    }
}
