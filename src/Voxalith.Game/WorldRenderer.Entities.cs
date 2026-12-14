using System.Numerics;
using Raylib_cs;
using Voxalith.Core;
using Voxalith.Core.World;

namespace Voxalith.Game;
public sealed partial class WorldRenderer {
    private void DrawRemotePlayers(Camera3D camera, float time) {
        // Если мы клиент — рисуем игроков, полученных от сервера
        if (GameClient.Active != null) {
            foreach (var rp in GameClient.Active.RemotePlayers) {
                if (rp.Dimension != _session.World.Dimension) continue;
                DrawSinglePlayerModel(camera, time, rp.Name, rp.Position, rp.Yaw, rp.Pitch, rp.IsMoving, rp.IsSneaking, rp.Health, rp.SelectedItemId, rp.OffhandItemId, rp.HelmetId, rp.ChestplateId, rp.LeggingsId, rp.BootsId, rp.ArmSwingTimer, rp.HurtTimer, rp.SkinName, rp.IsBlocking);
            }
        }
        // Если мы сервер/хост — рисуем подключившихся клиентов
        else if (GameServer.Active != null) {
            foreach (var cl in GameServer.Active.Clients) {
                if (cl.Dimension != _session.World.Dimension) continue;
                DrawSinglePlayerModel(camera, time, cl.Name, cl.Position, cl.Yaw, cl.Pitch, cl.IsMoving, cl.IsSneaking, cl.Health, cl.SelectedItemId, cl.OffhandItemId, cl.HelmetId, cl.ChestplateId, cl.LeggingsId, cl.BootsId, cl.ArmSwingTimer, cl.HurtTimer, cl.SkinName, cl.IsBlocking);
            }
        }
    }

    private static Color? GetArmorMaterialColor(int itemId) {
        if (itemId <= 0) return null;
        if (itemId == GameData.LeatherHelmetItem.Id || itemId == GameData.LeatherChestplateItem.Id || itemId == GameData.LeatherLeggingsItem.Id || itemId == GameData.LeatherBootsItem.Id)
            return new Color(160, 95, 55, 255); // Кожа
        if (itemId == GameData.IronHelmetItem.Id || itemId == GameData.IronChestplateItem.Id || itemId == GameData.IronLeggingsItem.Id || itemId == GameData.IronBootsItem.Id)
            return new Color(220, 220, 225, 255); // Железо
        if (itemId == GameData.DiamondHelmetItem.Id || itemId == GameData.DiamondChestplateItem.Id || itemId == GameData.DiamondLeggingsItem.Id || itemId == GameData.DiamondBootsItem.Id)
            return new Color(75, 225, 235, 255); // Алмаз
        return null;
    }

    private static Color GetBlockMaterialColor(ushort blockId) {
        if (blockId == GameData.BGrass.Id) return new Color(95, 170, 60, 255);
        if (blockId == GameData.BDirt.Id || blockId == GameData.BFarmland.Id) return new Color(134, 96, 67, 255);
        if (blockId == GameData.BStone.Id || blockId == GameData.BBedrock.Id) return new Color(128, 128, 128, 255);
        if (blockId == GameData.BCobblestone.Id || blockId == GameData.BMossyCobblestone.Id) return new Color(110, 110, 115, 255);
        if (blockId == GameData.BLog.Id) return new Color(103, 76, 45, 255);
        if (blockId == GameData.BPlanks.Id || blockId == GameData.BDoorLower.Id || blockId == GameData.BDoorUpper.Id) return new Color(185, 148, 90, 255);
        if (blockId == GameData.BLeaves.Id || blockId == GameData.BSapling.Id) return new Color(50, 140, 45, 255);
        if (blockId == GameData.BSand.Id || blockId == GameData.BChiseledSandstone.Id) return new Color(225, 210, 145, 255);
        if (blockId == GameData.BGravel.Id) return new Color(140, 135, 135, 255);
        if (blockId == GameData.BGlass.Id) return new Color(210, 240, 255, 180);
        if (blockId == GameData.BWater.Id) return new Color(60, 120, 235, 200);
        if (blockId == GameData.BLava.Id || blockId == GameData.BFire.Id) return new Color(255, 110, 20, 255);
        if (blockId == GameData.BCoalOre.Id) return new Color(45, 45, 45, 255);
        if (blockId == GameData.BIronOre.Id) return new Color(190, 165, 145, 255);
        if (blockId == GameData.BGoldOre.Id) return new Color(245, 215, 50, 255);
        if (blockId == GameData.BDiamondOre.Id) return new Color(85, 230, 245, 255);
        if (blockId == GameData.BObsidian.Id || blockId == GameData.BObsidianPillar.Id) return new Color(35, 25, 50, 255);
        if (blockId == GameData.BWorkbench.Id) return new Color(150, 115, 70, 255);
        if (blockId == GameData.BFurnace.Id) return new Color(105, 105, 110, 255);
        if (blockId == GameData.BChest.Id) return new Color(165, 115, 55, 255);
        if (blockId == GameData.BBed.Id || blockId == GameData.BBedHead.Id) return new Color(210, 45, 45, 255);
        if (blockId == GameData.BTNT.Id) return new Color(220, 50, 40, 255);
        if (blockId == GameData.BNetherrack.Id || blockId == GameData.BNetherBrick.Id) return new Color(125, 45, 45, 255);
        if (blockId == GameData.BSoulSand.Id) return new Color(85, 60, 50, 255);
        if (blockId == GameData.BGlowstone.Id) return new Color(245, 210, 100, 255);
        if (blockId == GameData.BNetherQuartzOre.Id) return new Color(230, 225, 220, 255);
        if (blockId == GameData.BEndStone.Id) return new Color(225, 228, 170, 255);
        if (blockId == GameData.BEndPortalFrame.Id) return new Color(60, 100, 85, 255);
        if (blockId == GameData.BEnderCrystal.Id) return new Color(220, 120, 255, 255);
        if (blockId == GameData.BChorusPlant.Id || blockId == GameData.BChorusFlower.Id) return new Color(175, 125, 175, 255);
        if (blockId == GameData.BWheatCrop.Id || blockId == GameData.BCarrotCrop.Id || blockId == GameData.BPotatoCrop.Id || blockId == GameData.BTallGrass.Id)
            return new Color(110, 180, 55, 255);
        if (blockId == GameData.BRedFlower.Id) return new Color(235, 45, 45, 255);
        if (blockId == GameData.BYellowFlower.Id) return new Color(250, 225, 45, 255);
        if (blockId == GameData.BJukebox.Id) return new Color(135, 95, 60, 255);
        return new Color(145, 145, 150, 255);
    }

    private void DrawHeldItemModel(int itemId, Vector3 itemPos, Vector3 light, Vector3 worldPos, bool isOffhand = false) {
        if (itemId <= 0) return;

        // 1. Блок в руке
        if (GameData.TryGetBlock((ushort)itemId, out var bDef) || (GameData.TryGetBlockByItem((ushort)itemId, out var bDef2) && (bDef = bDef2) != null)) {
            if (bDef.Id == GameData.BTorch.Id) {
                Raylib.DrawCube(itemPos, 0.05f, 0.26f, 0.05f, ShadeColor(new Color(135, 95, 55, 255), light, worldPos));
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.12f, 0f), 0.07f, 0.08f, 0.07f, new Color(255, 220, 70, 255));
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.13f, 0f), 0.04f, 0.06f, 0.04f, new Color(255, 110, 20, 255));
            } else {
                Color bCol = GetBlockMaterialColor(bDef.Id);
                float bSz = isOffhand ? 0.16f : 0.22f;
                Raylib.DrawCube(itemPos, bSz, bSz, bSz, ShadeColor(bCol, light, worldPos));
            }
            return;
        }

        // 2. Инструменты, оружие и предметы
        if (GameData.Items.TryGetValue((ushort)itemId, out var idef)) {
            var vis = GetHeldItemVisual(idef);
            Color handleCol = ShadeColor(new Color(125, 85, 45, 255), light, worldPos);
            Color headCol = ShadeColor(vis.MaterialColor, light, worldPos);

            if (vis.Shape == HeldItemShape.Sword) {
                Raylib.DrawCube(itemPos - new Vector3(0f, 0.08f, 0f), 0.04f, 0.14f, 0.04f, handleCol);
                Raylib.DrawCube(itemPos, 0.14f, 0.03f, 0.06f, headCol);
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.18f, 0f), 0.07f, 0.34f, 0.03f, headCol);
            } else if (vis.Shape == HeldItemShape.Pickaxe) {
                Raylib.DrawCube(itemPos, 0.04f, 0.38f, 0.04f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.17f, 0f), 0.24f, 0.06f, 0.06f, headCol);
            } else if (vis.Shape == HeldItemShape.Axe) {
                Raylib.DrawCube(itemPos, 0.04f, 0.38f, 0.04f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0.07f, 0.14f, 0f), 0.12f, 0.12f, 0.05f, headCol);
            } else if (vis.Shape == HeldItemShape.Shovel) {
                Raylib.DrawCube(itemPos, 0.04f, 0.38f, 0.04f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.17f, 0f), 0.11f, 0.12f, 0.03f, headCol);
            } else if (vis.Shape == HeldItemShape.Hoe) {
                Raylib.DrawCube(itemPos, 0.04f, 0.38f, 0.04f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0.06f, 0.17f, 0f), 0.12f, 0.05f, 0.04f, headCol);
            } else if (itemId == GameData.BowItem.Id) {
                Raylib.DrawCube(itemPos, 0.05f, 0.38f, 0.08f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0f, 0f, 0.04f), 0.02f, 0.36f, 0.01f, ShadeColor(Color.White, light, worldPos));
            } else if (itemId == GameData.TorchItem.Id) {
                Raylib.DrawCube(itemPos, 0.05f, 0.26f, 0.05f, handleCol);
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.12f, 0f), 0.07f, 0.08f, 0.07f, new Color(255, 220, 70, 255));
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.13f, 0f), 0.04f, 0.06f, 0.04f, new Color(255, 110, 20, 255));
            } else if (itemId == GameData.AppleItem.Id || itemId == GameData.GoldenAppleItem.Id) {
                Color aCol = itemId == GameData.GoldenAppleItem.Id ? new Color(255, 215, 0, 255) : new Color(225, 45, 40, 255);
                Raylib.DrawCube(itemPos, 0.13f, 0.13f, 0.13f, ShadeColor(aCol, light, worldPos));
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.08f, 0f), 0.02f, 0.04f, 0.02f, handleCol);
            } else if (itemId == GameData.BreadItem.Id) {
                Raylib.DrawCube(itemPos, 0.11f, 0.09f, 0.22f, ShadeColor(new Color(205, 145, 75, 255), light, worldPos));
            } else if (itemId == GameData.RawBeefItem.Id || itemId == GameData.CookedBeefItem.Id || itemId == GameData.RawPorkItem.Id || itemId == GameData.CookedPorkItem.Id) {
                Color mCol = (itemId == GameData.CookedBeefItem.Id || itemId == GameData.CookedPorkItem.Id) ? new Color(145, 75, 50, 255) : new Color(215, 95, 95, 255);
                Raylib.DrawCube(itemPos, 0.14f, 0.07f, 0.18f, ShadeColor(mCol, light, worldPos));
            } else if (itemId == GameData.EnderPearlItem.Id || itemId == GameData.EyeOfEnderItem.Id) {
                Color pCol = itemId == GameData.EyeOfEnderItem.Id ? new Color(75, 205, 145, 255) : new Color(35, 135, 125, 255);
                Raylib.DrawCube(itemPos, 0.12f, 0.12f, 0.12f, ShadeColor(pCol, light, worldPos));
            } else if (itemId == GameData.TotemItem.Id) {
                Raylib.DrawCube(itemPos, 0.09f, 0.18f, 0.06f, new Color(255, 215, 40, 255));
                Raylib.DrawCube(itemPos + new Vector3(0f, 0.04f, 0f), 0.18f, 0.05f, 0.04f, new Color(110, 225, 140, 255));
            } else if (itemId == GameData.IronIngotItem.Id || itemId == GameData.GoldIngotItem.Id) {
                Color ingCol = itemId == GameData.GoldIngotItem.Id ? new Color(250, 220, 50, 255) : new Color(225, 225, 230, 255);
                Raylib.DrawCube(itemPos, 0.09f, 0.06f, 0.18f, ShadeColor(ingCol, light, worldPos));
            } else {
                Raylib.DrawCube(itemPos, 0.11f, 0.22f, 0.11f, headCol);
            }
        }
    }

    private void DrawSinglePlayerModel(Camera3D camera, float time, string name, Vector3 pos, float yaw, float pitch, bool isMoving, bool isSneaking, float health, int selectedItemId, int offhandItemId, int helmetId, int chestId, int legsId, int bootsId, float armSwingTimer, float hurtTimer, string skinName, bool isBlocking = false) {
        DrawSoftShadow(pos - new Vector3(0f, 0.9f, 0f), 0.45f);
        var light = GetLightFactor(pos);
        var skinDef = SkinSystem.GetSkin(skinName);

        float walkSwing = isMoving ? MathF.Sin(time * 10f) * 0.45f : 0f;
        float armPunch = armSwingTimer > 0f ? MathF.Sin(armSwingTimer * MathF.PI) * 0.8f : 0f;

        var skinColor = ShadeColor(hurtTimer > 0f ? new Color(240, 80, 80, 255) : skinDef.SkinColor, light, pos);
        var hairColor = ShadeColor(skinDef.HairColor, light, pos);
        var shirtColor = ShadeColor(hurtTimer > 0f ? new Color(200, 60, 60, 255) : skinDef.ShirtColor, light, pos);
        var pantsColor = ShadeColor(hurtTimer > 0f ? new Color(160, 40, 40, 255) : skinDef.PantsColor, light, pos);
        var shoeColor = ShadeColor(skinDef.ShoeColor, light, pos);
        var eyeColor = ShadeColor(skinDef.EyeColor, Vector3.One, pos);
        var eyeWhite = ShadeColor(Color.White, light, pos);
        var detailColor = ShadeColor(skinDef.DetailColor, light, pos);

        Rlgl.PushMatrix();
        Rlgl.Translatef(pos.X, pos.Y, pos.Z);
        Rlgl.Rotatef(yaw * 180f / MathF.PI, 0f, 1f, 0f);

        if (isSneaking) {
            Rlgl.Translatef(0f, -0.15f, 0f);
        }

        // 1. Туловище
        Raylib.DrawCube(new Vector3(0f, 0f, 0f), 0.45f, 0.65f, 0.24f, shirtColor);
        // Нагрудник (броня)
        if (GetArmorMaterialColor(chestId) is { } cColor) {
            Raylib.DrawCube(new Vector3(0f, 0f, 0f), 0.48f, 0.67f, 0.27f, ShadeColor(cColor, light, pos));
        } else {
            // Вырез на шее (кожа)
            Raylib.DrawCube(new Vector3(0f, 0.26f, 0.121f), 0.12f, 0.12f, 0.01f, skinColor);
            // Детали одежды (пояс / ремень / эмблема)
            Raylib.DrawCube(new Vector3(0f, -0.28f, 0.121f), 0.452f, 0.08f, 0.01f, detailColor);
        }

        // 2. Голова с наклоном Pitch
        Rlgl.PushMatrix();
        Rlgl.Translatef(0f, 0.52f, 0f);
        Rlgl.Rotatef(-pitch * 180f / MathF.PI, 1f, 0f, 0f);

        Raylib.DrawCube(Vector3.Zero, 0.42f, 0.42f, 0.42f, skinColor);
        // Шлем (броня) или Волосы
        if (GetArmorMaterialColor(helmetId) is { } hColor) {
            Raylib.DrawCube(new Vector3(0f, 0.06f, 0f), 0.46f, 0.46f, 0.46f, ShadeColor(hColor, light, pos));
        } else {
            // Волосы
            Raylib.DrawCube(new Vector3(0f, 0.16f, 0f), 0.43f, 0.12f, 0.43f, hairColor);
            Raylib.DrawCube(new Vector3(0f, 0.05f, -0.16f), 0.43f, 0.22f, 0.12f, hairColor);
        }
        // Глаза (белок + зрачок цвета скина)
        Raylib.DrawCube(new Vector3(-0.11f, 0.02f, 0.215f), 0.08f, 0.06f, 0.01f, eyeWhite);
        Raylib.DrawCube(new Vector3(0.11f, 0.02f, 0.215f), 0.08f, 0.06f, 0.01f, eyeWhite);
        Raylib.DrawCube(new Vector3(-0.09f, 0.02f, 0.217f), 0.04f, 0.06f, 0.01f, eyeColor);
        Raylib.DrawCube(new Vector3(0.09f, 0.02f, 0.217f), 0.04f, 0.06f, 0.01f, eyeColor);
        // Нос
        Raylib.DrawCube(new Vector3(0f, -0.04f, 0.215f), 0.08f, 0.05f, 0.01f, detailColor);
        Rlgl.PopMatrix();

        // 3. Руки
        // Левая рука (качается при ходьбе или блокирует щитом)
        var lArmPos = isBlocking ? new Vector3(-0.20f, 0.12f, 0.28f) : new Vector3(-0.33f, 0.02f, walkSwing * 0.3f);
        Raylib.DrawCube(lArmPos, 0.18f, 0.65f, 0.18f, skinColor);
        Raylib.DrawCube(lArmPos + new Vector3(0f, 0.18f, 0f), 0.182f, 0.30f, 0.182f, shirtColor);

        // Предмет / Щит во второй руке (слева)
        if (offhandItemId > 0) {
            if (offhandItemId == GameData.ShieldItem.Id) {
                var shieldPos = isBlocking ? new Vector3(-0.06f, 0.10f, 0.42f) : (lArmPos + new Vector3(0f, -0.05f, 0.16f));
                Raylib.DrawCube(shieldPos, 0.36f, 0.48f, 0.06f, ShadeColor(new Color(155, 140, 115, 255), light, pos));
                Raylib.DrawCube(shieldPos + new Vector3(0f, 0f, 0.035f), 0.10f, 0.10f, 0.02f, ShadeColor(new Color(200, 200, 205, 255), light, pos));
            } else {
                var offPos = lArmPos + new Vector3(0f, -0.22f, 0.20f);
                DrawHeldItemModel(offhandItemId, offPos, light, pos, isOffhand: true);
            }
        }

        // Правая рука (качается при ходьбе + наносит удар/копает)
        var rArmPos = new Vector3(0.33f, 0.02f + armPunch * 0.2f, -walkSwing * 0.3f + armPunch * 0.4f);
        Raylib.DrawCube(rArmPos, 0.18f, 0.65f, 0.18f, skinColor);
        Raylib.DrawCube(rArmPos + new Vector3(0f, 0.18f, 0f), 0.182f, 0.30f, 0.182f, shirtColor);

        // 3D предмет в правой руке
        if (selectedItemId > 0) {
            var itemPos = rArmPos + new Vector3(0f, -0.22f, 0.20f + armPunch * 0.2f);
            DrawHeldItemModel(selectedItemId, itemPos, light, pos, isOffhand: false);
        }

        // 4. Ноги
        var lLegPos = new Vector3(-0.12f, -0.62f, -walkSwing * 0.35f);
        var rLegPos = new Vector3(0.12f, -0.62f, walkSwing * 0.35f);

        Raylib.DrawCube(lLegPos, 0.20f, 0.65f, 0.20f, pantsColor);
        Raylib.DrawCube(rLegPos, 0.20f, 0.65f, 0.20f, pantsColor);

        // Поножи (броня)
        if (GetArmorMaterialColor(legsId) is { } lColor) {
            Raylib.DrawCube(lLegPos, 0.22f, 0.55f, 0.22f, ShadeColor(lColor, light, pos));
            Raylib.DrawCube(rLegPos, 0.22f, 0.55f, 0.22f, ShadeColor(lColor, light, pos));
        }

        // Ботинки
        if (GetArmorMaterialColor(bootsId) is { } bColor) {
            Raylib.DrawCube(lLegPos - new Vector3(0f, 0.24f, -0.02f), 0.222f, 0.17f, 0.26f, ShadeColor(bColor, light, pos));
            Raylib.DrawCube(rLegPos - new Vector3(0f, 0.24f, -0.02f), 0.222f, 0.17f, 0.26f, ShadeColor(bColor, light, pos));
        } else {
            Raylib.DrawCube(lLegPos - new Vector3(0f, 0.25f, -0.02f), 0.202f, 0.15f, 0.24f, shoeColor);
            Raylib.DrawCube(rLegPos - new Vector3(0f, 0.25f, -0.02f), 0.202f, 0.15f, 0.24f, shoeColor);
        }

        Rlgl.PopMatrix();
    }

    public void DrawRemotePlayerNameTags(Camera3D camera) {
        if (GameClient.Active != null) {
            foreach (var rp in GameClient.Active.RemotePlayers) {
                if (rp.Dimension != _session.World.Dimension) continue;
                DrawPlayerNameTag2D(camera, rp.Name, rp.Position, rp.IsSneaking, rp.Health);
            }
        } else if (GameServer.Active != null) {
            foreach (var cl in GameServer.Active.Clients) {
                if (cl.Dimension != _session.World.Dimension) continue;
                DrawPlayerNameTag2D(camera, cl.Name, cl.Position, cl.IsSneaking, cl.Health);
            }
        }
    }

    private void DrawPlayerNameTag2D(Camera3D camera, string name, Vector3 pos, bool isSneaking, float health) {
        var namePos = pos + new Vector3(0f, isSneaking ? 1.05f : 1.25f, 0f);
        float dist = Vector3.Distance(camera.Position, namePos);
        if (dist < 0.8f || dist > 50f) return;

        var toTarget = namePos - camera.Position;
        var camFwd = Vector3.Normalize(camera.Target - camera.Position);
        if (Vector3.Dot(toTarget, camFwd) <= 0.1f) return;

        var sp = Raylib.GetWorldToScreen(namePos, camera);
        if (sp.X < -100 || sp.X > Raylib.GetScreenWidth() + 100 || sp.Y < -50 || sp.Y > Raylib.GetScreenHeight() + 50) return;

        float scale = Math.Clamp(1.0f - (dist / 65f), 0.55f, 1.0f);
        float fontSize = 13.5f * scale;
        float nameW = Fonts.Measure(name, fontSize);
        float tagH = 18f * scale;
        float tagW = nameW + 14f * scale;

        var tagRect = new Rectangle(sp.X - tagW / 2f, sp.Y - tagH / 2f, tagW, tagH);
        Raylib.DrawRectangleRounded(tagRect, 0.25f, 4, isSneaking ? new Color(15, 18, 26, 110) : new Color(15, 18, 26, 210));
        Fonts.DrawCentered(name, sp.X, sp.Y - 6f * scale, fontSize, isSneaking ? new Color(200, 205, 215, 140) : Color.White);

        // Полоска здоровья
        float hpPct = Math.Clamp(health / 20f, 0f, 1f);
        float barW = Math.Max(nameW, 32f * scale);
        float barH = 3.5f * scale;
        var hpBg = new Rectangle(sp.X - barW / 2f, sp.Y + tagH / 2f + 2f * scale, barW, barH);
        Raylib.DrawRectangleRounded(hpBg, 0.4f, 2, new Color(30, 30, 30, 180));
        if (hpPct > 0f) {
            Color hpCol = hpPct > 0.5f ? new Color(60, 225, 75, 240) : (hpPct > 0.25f ? new Color(240, 205, 45, 240) : new Color(240, 60, 50, 240));
            Raylib.DrawRectangleRounded(new Rectangle(hpBg.X, hpBg.Y, barW * hpPct, barH), 0.4f, 2, hpCol);
        }
    }

    public void DrawEntities(Camera3D camera) {
        float time = (float)Raylib.GetTime();

        // 1. Draw Remote Players (Multiplayer: Steve 3D Model, Head Pitch/Yaw, Item in Hand, 3D Name Tag)
        DrawRemotePlayers(camera, time);

        // Draw Local Player in 3rd person view (F5)
        if (_session.CameraPerspective != 0 && _session.Player.Health > 0f) {
            var p = _session.Player;
            int selectedItemId = p.SelectedItem?.Id ?? 0;
            int offhandItemId = p.OffhandItem?.Id ?? 0;
            int helmetId = p.Armor[0]?.Item.Definition.Id ?? 0;
            int chestId = p.Armor[1]?.Item.Definition.Id ?? 0;
            int legsId = p.Armor[2]?.Item.Definition.Id ?? 0;
            int bootsId = p.Armor[3]?.Item.Definition.Id ?? 0;
            DrawSinglePlayerModel(camera, time, p.Name, p.Position, p.Yaw, p.Pitch, p.IsMoving, p.IsCrouching, p.Health, selectedItemId, offhandItemId, helmetId, chestId, legsId, bootsId, p.SwingMarker, p.HurtTimer, p.SkinName, p.IsBlocking);
        }

        DrawBestiary(camera, time);

        // 3.3 Телеграф ударной волны Слизня Края: пульсирующее красное кольцо на земле
        if (_world.EndBoss is { Alive: true, IsDying: false } slamBoss && slamBoss.SlamWarningTimer > 0f) {
            float t = slamBoss.SlamWarningTimer / 0.6f;                 // 1 → 0
            byte alpha = (byte)(150 + 80 * MathF.Sin(time * 30f));      // быстрый пульс
            float radius = EndSlime.HalfSizeXZ + 3.2f + (1f - t) * 1.2f;
            var ground = FindGroundBelow(slamBoss.Position);
            if (ground.HasValue) {
                var gc = ground.Value;
                Raylib.DrawCircle3D(new Vector3(gc.X, gc.Y + 0.03f, gc.Z), radius, new Vector3(1, 0, 0), 90f,
                    new Color((byte)255, (byte)60, (byte)30, alpha));
                Raylib.DrawCircle3D(new Vector3(gc.X, gc.Y + 0.03f, gc.Z), radius * 0.62f, new Vector3(1, 0, 0), 90f,
                    new Color((byte)255, (byte)120, (byte)40, (byte)(alpha * 0.6f)));
            }
        }

        // 3.4 Телеграф сингулярности Истинного Слизня: фиолетовое сжимающееся кольцо вокруг игрока
        if (_world.TrueVoidBoss is { Alive: true, IsDying: false } tSlam && tSlam.SingularityWarningTimer > 0f) {
            float t = tSlam.SingularityWarningTimer / 0.6f;             // 1 → 0
            float radius = 4.5f * t + 1.2f;                             // сжимается к игроку
            byte alpha = (byte)(140 + 80 * MathF.Sin(time * 30f));
            var ground = FindGroundBelow(_session.Player.Position);
            if (ground.HasValue) {
                var gp = ground.Value;
                Raylib.DrawCircle3D(new Vector3(gp.X, gp.Y + 0.03f, gp.Z), radius, new Vector3(1, 0, 0), 90f,
                    new Color((byte)220, (byte)40, (byte)255, alpha));
                Raylib.DrawCircle3D(new Vector3(gp.X, gp.Y + 0.03f, gp.Z), radius * 0.55f, new Vector3(1, 0, 0), 90f,
                    new Color((byte)255, (byte)100, (byte)255, (byte)(alpha * 0.6f)));
            }
        }

        // 4. Draw Flying Arrows / Жемчуг / Око Эндера with lighting and fog
        foreach (var arr in _world.Arrows) {
            if (!arr.Alive) continue;
            var arrLight = GetLightFactor(arr.Position);
            var fwd = arr.Velocity.LengthSquared() > 0.01f ? Vector3.Normalize(arr.Velocity) : Vector3.UnitZ;
            Color bodyCol, tipCol, backCol;
            if (arr.IsSlimeSpit) {
                bodyCol = new Color(90, 200, 70, 255);    // плевок Слизня Края: тёмно-зелёный
                tipCol = new Color(160, 255, 120, 255);
                backCol = new Color(40, 110, 30, 255);
            } else if (arr.IsEnderPearl) {
                bodyCol = new Color(40, 200, 150, 255);   // жемчужно-зелёный
                tipCol = new Color(150, 255, 210, 255);
                backCol = new Color(20, 110, 85, 255);
            } else if (arr.IsEyeOfEnder) {
                bodyCol = new Color(200, 60, 60, 255);    // око: красное тело, янтарное яблоко
                tipCol = new Color(255, 200, 60, 255);
                backCol = new Color(110, 25, 20, 255);
            } else {
                bodyCol = new Color(175, 140, 95, 255);
                tipCol = new Color(190, 190, 190, 255);
                backCol = new Color(245, 245, 245, 255);
            }
            Raylib.DrawCube(arr.Position, 0.08f, 0.08f, 0.55f, ShadeColor(bodyCol, arrLight, arr.Position));
            Raylib.DrawCube(arr.Position + fwd * 0.26f, 0.12f, 0.12f, 0.12f, ShadeColor(tipCol, arrLight, arr.Position));
            Raylib.DrawCube(arr.Position - fwd * 0.24f, 0.14f, 0.14f, 0.14f, ShadeColor(backCol, arrLight, arr.Position));
        }

        // 5. Falling blocks with lighting and fog
        foreach (var f in _world.FallingBlocks) {
            if (!f.Alive) continue;
            var fallLight = GetLightFactor(f.Position);
            var tint = ShadeColor(BlockTint(f.Block.Id), fallLight, f.Position);
            Raylib.DrawCube(f.Position, 1.0f, 1.0f, 1.0f, tint);
            Raylib.DrawCubeWires(f.Position, 1.002f, 1.002f, 1.002f, ShadeColor(new Color(20, 20, 25, 180), fallLight, f.Position));
        }

    }

    /// <summary>
    /// Выброшенные предметы (billboard'ы) — рисуются ПОСЛЕДНИМИ в кадре (после неба,
    /// облаков и всех сущностей). Включён depth-тест: непрозрачные пиксели корректно
    /// закрывают то, что позади, а прозрачные смешиваются с ним (моб/облако видны
    /// сквозь прозрачную часть предмета), потому что ничто не рисуется после них.
    /// </summary>
    public void DrawPickups(Camera3D camera) {
        Rlgl.EnableDepthTest();
        foreach (var p in _world.Pickups) {
            if (p.Quantity <= 0) continue;

            DrawSoftShadow(p.Position, 0.22f);

            float bob = MathF.Sin(p.BobPhase + (float)Raylib.GetTime() * 3f) * 0.12f;
            var pos = p.Position + new Vector3(0f, bob + 0.25f, 0f);
            byte tile = TextureAtlas.ItemTile(p.Definition.Id);
            var src = TextureAtlas.TilePixelRect(tile);

            var light = GetLightFactor(p.Position);
            Color tint = ShadeColor(Color.White, light, p.Position);
            Raylib.DrawBillboardRec(camera, TextureAtlas.Atlas, src, pos, new Vector2(0.4f, 0.4f), tint);
        }
    }

    /// <summary>Ищет твёрдую землю под точкой (до 6 блоков вниз); null — если не нашли.</summary>
    private Vector3? FindGroundBelow(Vector3 pos) {
        int px = (int)MathF.Floor(pos.X);
        int pz = (int)MathF.Floor(pos.Z);
        int startY = (int)MathF.Floor(pos.Y);
        for (int y = startY; y >= startY - 6; y--) {
            if (_world.IsSolidAt(new Vec3i(px, y, pz))) {
                return new Vector3(pos.X, y + 1.0f, pos.Z);
            }
        }
        return null;
    }

    private void DrawSoftShadow(Vector3 pos, float baseRadius) {
        if (!SaveSystem.EntityShadows) return;
        float fogFactor = GetFogFactor(pos);
        if (fogFactor >= 0.95f) return;
        float maxDistSq = (SaveSystem.RenderDistanceSetting * 16f) * (SaveSystem.RenderDistanceSetting * 16f);
        if (Vector3.DistanceSquared(pos, _session.Camera.Position) > maxDistSq) return;

        float groundY = pos.Y;
        int px = (int)MathF.Floor(pos.X);
        int pz = (int)MathF.Floor(pos.Z);
        int startY = (int)MathF.Floor(pos.Y);
        for (int y = startY; y >= startY - 3; y--) {
            if (_world.IsSolidAt(new Vec3i(px, y, pz))) {
                groundY = y + 1.01f;
                break;
            }
        }
        
        float dist = pos.Y - groundY;
        if (dist > 3.5f || dist < -0.2f) return;
        
        float scale = Math.Clamp(1.0f - dist / 3.5f, 0f, 1f);
        float radius = baseRadius * scale;
        if (radius < 0.05f) return;
        
        byte alpha = (byte)(70 * scale * (1f - fogFactor));
        if (alpha < 2) return;
        Raylib.DrawCircle3D(new Vector3(pos.X, groundY, pos.Z), radius, new Vector3(1, 0, 0), 90f, new Color((byte)0, (byte)0, (byte)0, alpha));
    }
}
