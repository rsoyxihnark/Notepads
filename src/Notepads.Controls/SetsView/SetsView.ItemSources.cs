// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    using System.Reflection;
    using Windows.Foundation.Collections;
    using Windows.UI.Xaml;
    using Windows.UI.Xaml.Controls.Primitives;

    public partial class SetsView
    {
        private MethodInfo _removeItemsSourceMethod;

        protected override void OnItemsChanged(object e)
        {
            IVectorChangedEventArgs args = (IVectorChangedEventArgs)e;

            base.OnItemsChanged(e);

            if (args?.CollectionChange == CollectionChange.ItemRemoved && SelectedIndex == -1)
            {
                int startIndex = (int)args.Index + 1;
                if (startIndex > Items?.Count)
                {
                    startIndex = 0;
                }

                SelectedIndex = FindNextSetIndex(startIndex, -1);
            }

            SetsView_SizeChanged(this, null);
        }

        private void ItemContainerGenerator_ItemsChanged(object sender, ItemsChangedEventArgs e)
        {
            var action = (CollectionChange)e.Action;
            if (action == CollectionChange.Reset)
            {
                _hasLoaded = false;
            }
        }

        private void SetInitialSelection()
        {
            if (SelectedItem == null)
            {
                if (SelectedIndex >= 0 && SelectedIndex < Items.Count)
                {
                    SelectedItem = Items[SelectedIndex];
                }

                else if (Items.Count >= 1)
                {
                    SelectedItem = Items[0];
                }
            }
        }

        private int FindNextSetIndex(int startIndex, int direction)
        {
            int index = startIndex;
            if (direction != 0)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    index += direction;

                    if (index >= Items.Count)
                    {
                        index = 0;
                    }
                    else if (index < 0)
                    {
                        index = Items.Count - 1;
                    }

                    if (ContainerFromIndex(index) is SetsViewItem setItem && setItem.IsEnabled && setItem.Visibility == Visibility.Visible)
                    {
                        break;
                    }
                }
            }

            return index;
        }

        private void ItemsSource_PropertyChanged(DependencyObject sender, DependencyProperty dp)
        {
            if (ItemsSource != null)
            {
                _removeItemsSourceMethod = ItemsSource.GetType().GetMethod("Remove");
            }
            else
            {
                _removeItemsSourceMethod = null;
            }
        }
    }
}