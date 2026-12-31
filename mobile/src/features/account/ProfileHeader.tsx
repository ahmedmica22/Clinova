import { MaterialCommunityIcons } from "@expo/vector-icons";
import { File as LocalFile } from "expo-file-system";
import * as ImagePicker from "expo-image-picker";
import { Pressable, StyleSheet, View } from "react-native";
import type { AccountProfile } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Avatar } from "../../components/Avatar";
import { Bubble } from "../../components/Bubble";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { useAction } from "../../components/useAction";
import { useLoad } from "../../components/useLoad";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

const PHOTO = "/api/patient/account/photo";

// The web picker hands over a File; on a phone the chosen picture is read from its address.
function photoForm(asset: ImagePicker.ImagePickerAsset) {
  const form = new FormData();
  form.append("file", asset.file ?? (new LocalFile(asset.uri) as unknown as Blob));
  return form;
}

// Who is signed in, with a photo they can change from their own pictures.
export function ProfileHeader({ profile }: { profile: AccountProfile }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const photo = useLoad("photo", () => api.image(PHOTO));
  const name = `${profile.firstName} ${profile.lastName}`;

  async function choose() {
    const picked = await ImagePicker.launchImageLibraryAsync({
      mediaTypes: ["images"],
      allowsEditing: true, // a square crop
      aspect: [1, 1],
      quality: 0.5, // keeps it under the server's 2 MB limit
    });
    if (picked.canceled) return;
    if (await action.run(() => api.upload(PHOTO, photoForm(picked.assets[0])))) photo.reload();
  }

  return (
    <Card tone="primary">
      <Bubble size={160} color="rgba(255,255,255,0.10)" position={{ top: -70, end: -40 }} />
      <View style={styles.row}>
        <Pressable accessibilityRole="button" accessibilityLabel={t.changePhoto} disabled={action.busy} onPress={choose}>
          <View style={styles.ring}>
            <Avatar name={name} size={76} round photo={photo.data ?? undefined} />
          </View>
          <View style={styles.badge}>
            <MaterialCommunityIcons name="camera" size={15} color={colors.onLight} />
          </View>
        </Pressable>
        <View style={styles.details}>
          <Text variant="title" style={styles.strong}>{name}</Text>
          <Text style={styles.soft}>{profile.email}</Text>
          <Pressable accessibilityRole="button" disabled={action.busy} hitSlop={spacing.small} onPress={choose}>
            <Text style={styles.change}>{action.busy ? t.loading : t.changePhoto}</Text>
          </Pressable>
        </View>
      </View>
      <ActionMessage message={action.message} />
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  badge: {
    position: "absolute",
    bottom: -2,
    end: -2,
    width: 26,
    height: 26,
    borderRadius: 13,
    alignItems: "center",
    justifyContent: "center",
    backgroundColor: colors.onPrimary,
  },
  ring: { padding: 3, borderRadius: 999, backgroundColor: "rgba(255,255,255,0.35)" },
  strong: { color: colors.onPrimary },
  soft: { color: "rgba(255,255,255,0.85)", fontSize: 13 },
  details: { flex: 1, gap: 2 },
  change: { color: colors.onPrimary, fontWeight: "700", textDecorationLine: "underline" },
});
