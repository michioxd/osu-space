using System;
using System.Collections.Generic;
using System.IO;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Input.Bindings;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Space.Localisation;
using osuTK;
using osuTK.Input;

namespace osu.Game.Rulesets.Space.Edit
{
    public partial class SpaceSaveFilePickerScreen : OsuFocusedOverlayContainer
    {
        private readonly Action<string> onPathSelected;
        private readonly Func<string> defaultFileNameProvider;
        private readonly bool isImport;
        private readonly Func<bool> showDirectSaveButtonProvider;
        private readonly Action onDirectSaveRequested;

        protected override bool DimMainContent => false;

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(
            OverlayColourScheme.Blue
        );
        private Container contentContainer = null!;
        private Container selectorHost = null!;
        private Container loadingContainer = null!;
        private LoadingSpinner loadingSpinner = null!;
        private RoundedButton saveButton = null!;
        private FormTextBox fileNameTxt = null!;

        private const float duration = 250;
        private static readonly string[] import_file_extensions = { ".osu", ".sspm", ".txt" };

        private OsuDirectorySelector directorySelector;
        private OsuFileSelector fileSelector;
        private bool selectorLoadRequested;

        public SpaceSaveFilePickerScreen(
            Action<string> onPathSelected,
            Func<string> defaultFileNameProvider,
            bool isImport = false,
            Func<bool> showDirectSaveButtonProvider = null,
            Action onDirectSaveRequested = null
        )
        {
            this.onPathSelected = onPathSelected;
            this.defaultFileNameProvider = defaultFileNameProvider;
            this.isImport = isImport;
            this.showDirectSaveButtonProvider = showDirectSaveButtonProvider;
            this.onDirectSaveRequested = onDirectSaveRequested;
            RelativeSizeAxes = Axes.Both;
            Depth = float.MinValue;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = Colour4.Black,
                    Alpha = 0.5f,
                },
                contentContainer = new Container
                {
                    Masking = true,
                    CornerRadius = 10,
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Size = new Vector2(0.6f, 0.9f),
                    Children = new Drawable[]
                    {
                        new Box
                        {
                            Colour = colourProvider.Background5,
                            RelativeSizeAxes = Axes.Both,
                        },
                        new GridContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding(0),
                            RowDimensions = new[]
                            {
                                new Dimension(GridSizeMode.AutoSize),
                                new Dimension(GridSizeMode.Distributed),
                                new Dimension(GridSizeMode.AutoSize),
                            },
                            Content = new[]
                            {
                                new Drawable[]
                                {
                                    new OsuSpriteText
                                    {
                                        Padding = new MarginPadding(20),
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Text = isImport
                                            ? SpaceStrings.Get(
                                                "Please select a beatmap file to import:"
                                            )
                                            : SpaceStrings.Get(
                                                "Please select where to save this beatmap:"
                                            ),
                                        Font = OsuFont.Default.With(size: 20),
                                    },
                                },
                                new Drawable[]
                                {
                                    selectorHost = new Container
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Children = new Drawable[]
                                        {
                                            loadingContainer = new Container
                                            {
                                                RelativeSizeAxes = Axes.Both,
                                                Children = new Drawable[]
                                                {
                                                    loadingSpinner = new LoadingSpinner
                                                    {
                                                        Anchor = Anchor.Centre,
                                                        Origin = Anchor.Centre,
                                                    },
                                                },
                                            },
                                        },
                                    },
                                },
                                new Drawable[] { createFooter() },
                            },
                        },
                    },
                },
            };

            loadingSpinner.Show();

            if (!isImport)
                fileNameTxt.Current.BindValueChanged(_ => updateActionButtonState(), true);

            updateActionButtonState();
        }

        protected override void Update()
        {
            base.Update();
        }

        protected override void PopIn()
        {
            if (!selectorLoadRequested)
            {
                selectorLoadRequested = true;
                loadSelector();
            }

            if (!isImport)
                fileNameTxt.Current.Value = defaultFileNameProvider?.Invoke() ?? string.Empty;

            contentContainer.ScaleTo(0.96f).ScaleTo(1, duration, Easing.OutQuint);
            this.FadeInFromZero(duration);
        }

        protected override void PopOut()
        {
            contentContainer.ScaleTo(0.98f, duration, Easing.OutQuint);
            this.FadeOut(duration, Easing.OutQuint);
        }

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            if (!e.Repeat && e.Key == Key.Escape)
            {
                Hide();
                return true;
            }

            return base.OnKeyDown(e);
        }

        private void confirmSelection()
        {
            if (isImport)
            {
                string selectedFile = fileSelector?.CurrentFile.Value?.FullName;

                if (string.IsNullOrWhiteSpace(selectedFile))
                    return;

                onPathSelected(selectedFile);
                Hide();
                return;
            }

            string fileName = fileNameTxt.Current.Value;
            string path = directorySelector?.CurrentPath.Value?.ToString();

            if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(path))
                return;

            onPathSelected(Path.Combine(path, fileName));
            Hide();
        }

        private Drawable createFooter()
        {
            List<Drawable> children = new List<Drawable>();

            if (!isImport)
            {
                children.Add(
                    new SettingsItemV2(
                        fileNameTxt = new FormTextBox
                        {
                            Caption = SpaceStrings.Get("File name"),
                            RelativeSizeAxes = Axes.X,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                        }
                    )
                );
            }

            var cancelButton = new PickerButton(secondary: true)
            {
                Text = SpaceStrings.Get("Cancel"),
                Action = Hide,
            };

            saveButton = new PickerButton
            {
                Text = isImport ? SpaceStrings.Get("Import") : SpaceStrings.Get("Save"),
                Action = confirmSelection,
                Enabled = { Value = false },
            };

            var columns = new[] { new Dimension(), new Dimension(GridSizeMode.Absolute, 10) };
            Drawable[] buttons = { cancelButton, null, saveButton };
            bool showDirectSave = !isImport && (showDirectSaveButtonProvider?.Invoke() ?? false);

            if (showDirectSave)
            {
                var directSaveButton = new PickerButton(secondary: true)
                {
                    Text = SpaceStrings.Get("Save directly (NOT RECOMMENDED)"),
                    Action = () =>
                    {
                        Hide();
                        onDirectSaveRequested?.Invoke();
                    },
                };

                columns = new[]
                {
                    new Dimension(GridSizeMode.Relative, 0.2f),
                    new Dimension(GridSizeMode.Absolute, 10),
                    new Dimension(GridSizeMode.Relative, 0.2f),
                    new Dimension(GridSizeMode.Absolute, 10),
                };
                buttons = new Drawable[] { cancelButton, null, saveButton, null, directSaveButton };
            }

            children.Add(
                new GridContainer
                {
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    AutoSizeAxes = Axes.Y,
                    RelativeSizeAxes = Axes.X,
                    Width = showDirectSave ? 1 : 0.5f,
                    Padding = new MarginPadding { Horizontal = 10, Bottom = 10 },
                    ColumnDimensions = columns,
                    RowDimensions = new[] { new Dimension(GridSizeMode.AutoSize) },
                    Content = new[] { buttons },
                }
            );

            return new FillFlowContainer
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                RelativeSizeAxes = Axes.X,
                Spacing = new Vector2(10),
                Children = children.ToArray(),
            };
        }

        private partial class PickerButton : RoundedButton
        {
            public PickerButton(bool secondary = false)
            {
                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;
                RelativeSizeAxes = Axes.X;
                Width = 1;
                SpriteText.AllowMultiline = true;
                SpriteText.Padding = new MarginPadding { Horizontal = 8 };

                if (secondary)
                    BackgroundColour = Color4Extensions.FromHex("593790");
            }

            protected override void Update()
            {
                base.Update();

                if (DrawWidth <= SpriteText.Padding.TotalHorizontal)
                    return;

                SpriteText.MaxWidth = DrawWidth;
                Height = Math.Max(40, SpriteText.Height + 12);
            }
        }

        private void loadSelector()
        {
            if (isImport)
                loadFileSelector();
            else
                loadDirectorySelector();
        }

        private void loadDirectorySelector()
        {
            if (directorySelector != null)
                return;

            saveButton.Enabled.Value = false;

            LoadComponentAsync(
                new OsuDirectorySelector { RelativeSizeAxes = Axes.Both },
                selector =>
                {
                    Schedule(() =>
                    {
                        if (IsDisposed)
                            return;

                        selectorHost.Child = directorySelector = selector;
                        directorySelector.CurrentPath.BindValueChanged(
                            _ => updateActionButtonState(),
                            true
                        );
                        loadingContainer.Hide();
                        updateActionButtonState();
                    });
                }
            );
        }

        private void loadFileSelector()
        {
            if (fileSelector != null)
                return;

            saveButton.Enabled.Value = false;

            LoadComponentAsync(
                new OsuFileSelector(validFileExtensions: import_file_extensions)
                {
                    RelativeSizeAxes = Axes.Both,
                },
                selector =>
                {
                    Schedule(() =>
                    {
                        if (IsDisposed)
                            return;

                        selectorHost.Child = fileSelector = selector;
                        fileSelector.CurrentFile.BindValueChanged(
                            _ => updateActionButtonState(),
                            true
                        );
                        loadingContainer.Hide();
                        updateActionButtonState();
                    });
                }
            );
        }

        private void updateActionButtonState()
        {
            if (saveButton == null)
                return;

            if (isImport)
            {
                saveButton.Enabled.Value = fileSelector?.CurrentFile.Value != null;
                return;
            }

            saveButton.Enabled.Value =
                directorySelector?.CurrentPath.Value != null
                && !string.IsNullOrWhiteSpace(fileNameTxt?.Current.Value);
        }

        public override bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Action == GlobalAction.Select && saveButton.Enabled.Value)
            {
                confirmSelection();
                return true;
            }

            return base.OnPressed(e);
        }
    }
}
